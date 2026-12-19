#!/usr/bin/env python3

import argparse
import json
import math
import os
from pathlib import Path
import subprocess
import sys
import tempfile


ROOT = Path(__file__).resolve().parent.parent
FIXTURE = ROOT / "scripts/fixtures/cross_platform_differential_cases.json"
TEST_DIR = ROOT / "NotchMuseWindows/tests/NotchMuse.Tests"
TEST_SOURCE = TEST_DIR / "CrossPlatformDifferentialTests.cs"
PORTABLE_PROJECT = Path("/tmp/nm-check/PortableTests.csproj")
LOCAL_DOTNET = Path("/tmp/notchmuse-pre091-sdk/dotnet")
TEST_FILTER = (
    "FullyQualifiedName=NotchMuse.Tests.CrossPlatformDifferentialTests."
    "AllDifferentialCasesEvaluateCleanlyAndExportWhenRequested"
)
TIME_TOLERANCE = 0.001
MISSING = object()


def run_swift(work_dir):
    package = ROOT / "MenuBarLyrics"
    build = package / ".build/debug"
    sources = package / "Sources/MenuBarLyrics"
    binary = work_dir / "swift_diff_runner"

    subprocess.run(
        ["swift", "build", "--disable-sandbox", "--package-path", str(package)],
        cwd=ROOT,
        stdout=sys.stderr,
        check=True,
    )
    subprocess.run(
        [
            "swiftc",
            "-parse-as-library",
            "-O",
            "-swift-version",
            "5",
            "-I",
            str(build / "Modules"),
            str(build / "LyricsCore.build/LyricClock.swift.o"),
            str(build / "LyricsCore.build/LyricFrame.swift.o"),
            str(build / "LyricsCore.build/LyricParser.swift.o"),
            str(sources / "Players/SpotifyReader.swift"),
            str(sources / "Lyrics/LyricsCandidate.swift"),
            str(sources / "Lyrics/TrackMatcher.swift"),
            str(sources / "Lyrics/LyricsSelection.swift"),
            str(ROOT / "scripts/swift_diff_runner.swift"),
            "-o",
            str(binary),
        ],
        cwd=ROOT,
        check=True,
    )

    result = subprocess.run(
        [str(binary), str(FIXTURE)],
        cwd=ROOT,
        stdout=subprocess.PIPE,
        encoding="utf-8",
        check=True,
    )
    return json.loads(result.stdout)


def test_project(dotnet, env):
    if PORTABLE_PROJECT.is_file():
        probe = subprocess.run(
            [
                dotnet, "msbuild", str(PORTABLE_PROJECT),
                "-nologo", "-getItem:Compile",
            ],
            cwd=ROOT,
            env=env,
            capture_output=True,
            encoding="utf-8",
        )
        if probe.returncode == 0:
            try:
                items = json.loads(probe.stdout)["Items"]["Compile"]
            except (ValueError, KeyError, TypeError):
                items = []
            for item in items:
                if Path(item["FullPath"]).resolve() == TEST_SOURCE.resolve():
                    return PORTABLE_PROJECT

    return TEST_DIR / "NotchMuse.Tests.csproj"


def run_csharp(work_dir):
    local_sdk = LOCAL_DOTNET.is_file()
    dotnet = str(LOCAL_DOTNET) if local_sdk else "dotnet"
    env = os.environ.copy()
    env.setdefault("DOTNET_NOLOGO", "1")
    if local_sdk:
        env.setdefault("DOTNET_CLI_HOME", "/tmp/notchmuse-pre091-sdk")
        env.setdefault("NUGET_PACKAGES", "/tmp/notchmuse-pre091-nuget")

    project = test_project(dotnet, env)
    output = work_dir / "windows_results.json"
    cmd = [
        dotnet, "test", str(project),
        "--filter", TEST_FILTER,
        "-e", f"NOTCHMUSE_DIFF_OUT={output}",
        "-e", f"NOTCHMUSE_DIFF_REPO_ROOT={ROOT}",
    ]
    if local_sdk:
        cmd.extend(["-c", "Release", "--no-restore"])
    subprocess.run(
        cmd,
        cwd=ROOT,
        env=env,
        stdout=sys.stderr,
        check=True,
    )
    if not output.is_file():
        raise RuntimeError(f"{project.name} did not export {output.name}.")
    return json.loads(output.read_text(encoding="utf-8"))


def index_cases(rows, source):
    indexed = {}
    for row in rows:
        case_id = row["id"]
        if not isinstance(case_id, str) or not case_id:
            raise ValueError(f"{source} contains an invalid case id.")
        if case_id in indexed:
            raise ValueError(f"{source} contains duplicate case id {case_id!r}.")
        indexed[case_id] = row
    return indexed


def show(value):
    if value is MISSING:
        return "(missing)"
    return json.dumps(value, ensure_ascii=False, sort_keys=True)


def add_difference(details, field, swift, windows):
    details.append(f"{field} (Swift {show(swift)}, C# {show(windows)})")


def times_match(swift, windows):
    if swift is None or windows is None:
        return swift is None and windows is None
    return math.isclose(swift, windows, rel_tol=0.0, abs_tol=TIME_TOLERANCE)


def compare_case(swift, windows):
    details = []

    # Swift's synthesized Encodable omits nil optional properties.
    for field in ("winnerProvider", "winnerId"):
        left, right = swift.get(field), windows.get(field)
        if left != right:
            add_difference(details, field, left, right)

    equivalent_rejection = (
        swift.get("winnerProvider") is None
        and windows.get("winnerProvider") is None
        and swift["rejected"] == windows["rejected"]
        and {swift["reason"], windows["reason"]}
        == {"rejected", "no_verified_candidate"}
    )
    for field in ("reason", "lineCount"):
        left, right = swift[field], windows[field]
        if left != right and not (field == "reason" and equivalent_rejection):
            add_difference(details, field, left, right)

    for field in ("candidateScores", "rejected"):
        left, right = swift[field], windows[field]
        for provider in sorted(left.keys() | right.keys()):
            left_value = left.get(provider, MISSING)
            right_value = right.get(provider, MISSING)
            if left_value == right_value:
                continue

            # Preserve exact scores except for matching artist rejections
            # where both engines score below the acceptance threshold.
            rejection = swift["rejected"].get(provider)
            if (
                field == "candidateScores"
                and isinstance(rejection, str)
                and "artist" in rejection
                and rejection == windows["rejected"].get(provider)
                and type(left_value) is int
                and type(right_value) is int
                and left_value < 82
                and right_value < 82
            ):
                continue

            add_difference(details, f"{field}[{provider}]", left_value, right_value)

    for field in ("firstLineTime", "lastLineTime"):
        left, right = swift.get(field), windows.get(field)
        if not times_match(left, right):
            add_difference(details, field, left, right)

    return details


def compare_cases(fixture_ids, durations, swift, windows):
    comparisons = []
    case_ids = list(fixture_ids)
    case_ids.extend(sorted((swift.keys() | windows.keys()) - fixture_ids.keys()))

    for case_id in case_ids:
        extension = case_id in durations and durations[case_id] <= 0
        details = []
        if case_id not in fixture_ids:
            details.append("Unexpected case id")
        if case_id not in swift:
            details.append("Missing Swift result")
        if case_id not in windows:
            details.append("Missing C# result")
        if case_id in swift and case_id in windows:
            details.extend(compare_case(swift[case_id], windows[case_id]))
        comparisons.append((case_id, details, extension))

    return comparisons


def markdown_cell(value):
    return value.replace("\\", "\\\\").replace("|", "\\|").replace("\n", " ")


def render_report(comparisons):
    shared = [(case_id, details) for case_id, details, extension in comparisons
              if not extension]
    matches = sum(not details for _, details in shared)
    divergences = len(shared) - matches
    extensions = sum(extension for _, _, extension in comparisons)
    lines = [
        "# Cross-platform differential results",
        "",
        "| Shared core cases | Matches | Divergences | Windows-only extensions |",
        "| ---: | ---: | ---: | ---: |",
        f"| {len(shared)} | {matches} | {divergences} | {extensions} |",
        "",
        "| Case | Result | Details |",
        "| --- | --- | --- |",
    ]
    for case_id, details, extension in comparisons:
        status = (
            "Windows-only extension (unknown duration)"
            if extension else "Divergence" if details else "Match"
        )
        lines.append(
            f"| {markdown_cell(case_id)} | {status} | "
            f"{'<br>'.join(markdown_cell(detail) for detail in details)} |"
        )
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description="Compare NotchMuse Swift and C# fixture results.")
    parser.add_argument("--report", type=Path, help="Write the Markdown summary to this path.")
    args = parser.parse_args()

    try:
        fixture = json.loads(FIXTURE.read_text(encoding="utf-8"))
        fixture_rows = fixture if isinstance(fixture, list) else fixture["cases"]
        fixture_ids = index_cases(fixture_rows, "Fixture")
        durations = {
            row["id"]: row["track"]["duration"] for row in fixture_rows
        }

        with tempfile.TemporaryDirectory(prefix="notchmuse-diff-") as temp:
            work_dir = Path(temp)
            swift = index_cases(run_swift(work_dir)["results"], "Swift")
            windows = index_cases(run_csharp(work_dir)["results"], "C#")

        comparisons = compare_cases(fixture_ids, durations, swift, windows)
        report = render_report(comparisons)
        print(report, end="")
        if args.report is not None:
            args.report.parent.mkdir(parents=True, exist_ok=True)
            args.report.write_text(report, encoding="utf-8")

        return 1 if any(
            details for _, details, extension in comparisons if not extension
        ) else 0
    except (OSError, ValueError, KeyError, TypeError, RuntimeError,
            subprocess.CalledProcessError) as exc:
        print(f"Cross-platform differential run failed: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
