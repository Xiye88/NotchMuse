"""Summarize NotchMuse crash groups for recent UTC calendar days."""

import argparse
from contextlib import closing
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import sqlite3

from crash_ingest import DEFAULT_CRASH_DB

TOP_GROUPS = """
WITH recent AS (
    SELECT fingerprint, COUNT(*) AS occurrences, MAX(id) AS last_event
    FROM crash_events WHERE date_utc >= ? GROUP BY fingerprint
)
SELECT g.fingerprint, g.platform, g.exception_type, r.occurrences, e.app_version, g.sample_message
FROM recent r JOIN crash_groups g ON g.fingerprint = r.fingerprint
JOIN crash_events e ON e.id = r.last_event
ORDER BY r.occurrences DESC, r.last_event DESC LIMIT 10
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--days", type=int, default=7, help="Number of UTC calendar days including today")
    parser.add_argument("--db", default=os.environ.get("NOTCHMUSE_CRASH_DB") or DEFAULT_CRASH_DB)
    args = parser.parse_args()
    if not 1 <= args.days <= 36500:
        parser.error("--days must be between 1 and 36500")
    since = (datetime.now(timezone.utc).date() - timedelta(days=args.days - 1)).isoformat()
    path = Path(args.db).resolve()
    try:
        with closing(sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)) as db:
            db.execute("BEGIN")
            total, unique = db.execute("""
                SELECT COUNT(*), COUNT(DISTINCT fingerprint) FROM crash_events WHERE date_utc >= ?
                """, (since,)).fetchone()
            platforms = dict(db.execute("""
                SELECT platform, COUNT(*) FROM crash_events WHERE date_utc >= ? GROUP BY platform
                """, (since,)))
            groups = db.execute(TOP_GROUPS, (since,)).fetchall()
    except sqlite3.Error:
        parser.exit(1, "Could not read the NotchMuse crash database.\n")

    print(f"UTC since {since} ({args.days} days)")
    print(f"Total crash events: {total}")
    print(f"Unique crash groups: {unique}")
    for platform in ("macOS", "windows"):
        print(f"{platform}: {platforms.get(platform, 0)}")
    print("\nFingerprint               Platform  Occurrences  Last app version  Exception type / Sample message")
    for fingerprint, platform, exception, count, version, message in groups:
        quoted = [json.dumps(value, ensure_ascii=False) for value in (version, exception, message)]
        print(f"{fingerprint}  {platform:8}  {count:11}  {quoted[0]:16}  {quoted[1]} / {quoted[2]}")


if __name__ == "__main__":
    main()
