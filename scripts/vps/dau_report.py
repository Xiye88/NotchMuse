#!/usr/bin/env python3
"""Report NotchMuse active devices and app telemetry from VPS JSONL logs."""

import argparse
from bisect import bisect_right
from collections import Counter, defaultdict
from datetime import date, datetime, timedelta, timezone
import json
import re
from statistics import mean, median


BUILD = re.compile(r"(?:^|\s)NotchMuse(?:-Windows)?/([0-9][A-Za-z0-9.+-]*)")
PLATFORMS = ("macOS", "Windows")


def dated_rows(path, id_key):
    try:
        source = open(path, "rb")
    except FileNotFoundError:
        return
    with source:
        for line in source:
            if not line.strip():
                continue
            try:
                row = json.loads(line.decode("utf-8"))
                if isinstance(row, dict) and isinstance(row.get(id_key), str) and row[id_key]:
                    yield date.fromisoformat(row["date"]), row
            except (KeyError, TypeError, ValueError, RecursionError):
                continue


def count_labels(pairs, limit=None):
    counts = Counter(label for label, _ in set(pairs))
    ranked = sorted(counts.items(), key=lambda item: (-item[1], item[0]))
    return ", ".join(f"{label}:{count}" for label, count in ranked[:limit])


def report_active(path, days):
    print("All-Version Active Devices (appcast / announcements, covers v0.8.x + v0.9.x)")
    by_day = defaultdict(list)
    for day, row in dated_rows(path, "uid"):
        by_day[day].append(row)
        if len(by_day) > days:
            del by_day[min(by_day)]
    if not by_day:
        print("No appcast / announcements activity recorded yet.")
        return

    daily_dau = []
    weeks = defaultdict(lambda: defaultdict(set))
    covered_days = covered_rows = total_rows = 0
    for day, rows in sorted(by_day.items()):
        dau = len({row["uid"] for row in rows})
        daily_dau.append(dau)
        builds = {match[1] for row in rows if (match := BUILD.search(str(row.get("ua", ""))))}
        geo = count_labels((str(row.get("country") or "XX"), row["uid"]) for row in rows)
        print(f"{day} | DAU={dau} | Builds=[{', '.join(sorted(builds))}] | Geo=[{geo}]")

        year, week, _ = day.isocalendar()
        wuids = [row["wuid"] for row in rows if isinstance(row.get("wuid"), str) and row["wuid"]]
        covered_days += bool(wuids)
        covered_rows += len(wuids)
        total_rows += len(rows)
        for wuid in wuids:
            weeks[(year, week)][wuid].add(day)

    print(f"Avg DAU ({len(daily_dau)}d): {mean(daily_dau):.1f}")
    partial = covered_rows < total_rows
    if partial:
        print(f"wuid coverage: {covered_days}/{len(by_day)} days (pre-upgrade legacy rows only have daily uid; "
              "weekly WAU cannot be retroactively computed from daily uid)")
        if covered_rows:
            print(f"ISO-week metrics for covered rows only ({covered_rows}/{total_rows} rows):")
    for (year, week), devices in sorted(weeks.items()):
        multi_day = sum(len(active_days) >= 2 for active_days in devices.values())
        print(f"{year}-W{week:02d} | WAU={len(devices)} | >=2d={multi_day}")


def report_duration(device_days):
    minutes = []
    heartbeats = 0
    for events in device_days.values():
        timestamps, names = zip(*events)
        count = names.count("app_active_heartbeat")
        heartbeats += count
        span = (max(timestamps) - min(timestamps)).total_seconds() / 60.0
        minutes.append(max(count * 30.0, span))

    print("Daily Active / Stay Duration (30-min heartbeat intervals)")
    print(f"Device-days={len(minutes)} | Heartbeats={heartbeats}")
    if minutes:
        print(f"Median={median(minutes):.1f}m | Mean={mean(minutes):.1f}m")
    else:
        print("Median=n/a | Mean=n/a")
    buckets = Counter(bisect_right((30, 120, 360), value) for value in minutes)
    labels = ("<30m", "30m-2h", "2h-6h", "6h+")
    print(" | ".join(f"{label}={buckets[index]}" for index, label in enumerate(labels)))


def report_events(path, days, as_of):
    print("\nApp Telemetry (v0.9.0+ Mac & v0.9.1+ Windows via /t/capture/)")
    start = as_of - timedelta(days=days - 1)
    prior_start = start - timedelta(days=days)
    device_days = defaultdict(list)
    active_dates = defaultdict(set)
    platforms = defaultdict(set)
    installs = set()
    prior = set()
    versions = set()
    countries = set()
    has_events = False
    for day, row in dated_rows(path, "did"):
        event, platform = row.get("event"), row.get("platform")
        if not isinstance(event, str) or not event or platform not in PLATFORMS:
            continue
        try:
            timestamp = datetime.strptime(row["ts"], "%Y-%m-%dT%H:%M:%SZ")
        except (KeyError, TypeError, ValueError):
            continue
        if timestamp.date() != day:
            continue
        has_events = True
        did = row["did"]
        if prior_start <= day < start:
            prior.add(did)
        if not start <= day <= as_of:
            continue
        active_dates[did].add(day)
        platforms[platform].add(did)
        versions.add((str(row.get("version") or "unknown"), did))
        countries.add((str(row.get("country") or "XX"), did))
        device_days[(did, day)].append((timestamp, event))
        if event == "app_launched" and row.get("first") is True:
            installs.add(did)

    if not has_events:
        print("No /t/capture/ app telemetry events recorded yet (just enabled; populates automatically as v0.9.0+ clients launch/heartbeat).")
        return

    wau = len(active_dates)
    daily = Counter(day for _, day in device_days)
    split = " | ".join(f"{platform}={len(platforms[platform])}" for platform in PLATFORMS)
    print(f"Window (UTC): {start} to {as_of}")
    print(f"WAU | Total={wau} | {split}")
    print("Daily DAU")
    for offset in range(days):
        day = start + timedelta(days=offset)
        print(f"{day} | DAU={daily[day]}")
    print(f"Avg DAU ({days}d): {len(device_days) / days:.1f}")
    print(f"New Installs: {len(installs)}")
    print(f"Top Versions (devices): {count_labels(versions, 5) or 'n/a'}")
    print(f"Top Countries (devices): {count_labels(countries, 5) or 'n/a'}")

    print("Multi-day Retention")
    for threshold in (2, 3):
        retained = sum(len(dates) >= threshold for dates in active_dates.values())
        percent = retained / wau if wau else 0
        print(f">={threshold}d: {retained}/{wau} ({percent:.1%})")
    if prior:
        returning = len(prior.intersection(active_dates))
        print(f"WoW Returning Users: {returning}/{len(prior)} ({returning / len(prior):.1%})")
    else:
        print(f"WoW Returning Users: Pending (need >={2 * days}d data)")

    report_duration(device_days)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--days", type=int, default=7)
    parser.add_argument("--active-log", default="/var/log/notchmuse-active.jsonl")
    parser.add_argument("--events-log", default="/var/log/notchmuse-app-events.jsonl")
    parser.add_argument("--as-of", type=date.fromisoformat, help=argparse.SUPPRESS)
    args = parser.parse_args(argv)
    as_of = args.as_of or datetime.now(timezone.utc).date()
    if args.days < 1 or 2 * args.days > as_of.toordinal() + 1:
        parser.error("--days must be positive and keep both windows within the calendar")

    report_active(args.active_log, args.days)
    report_events(args.events_log, args.days, as_of)


if __name__ == "__main__":
    main()
