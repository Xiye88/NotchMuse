"""Summarize aggregate NotchMuse tool usage without exposing request content."""

import argparse
from contextlib import closing
from datetime import datetime, timedelta, timezone
import os
from pathlib import Path
import sqlite3

from llm_tools import DEFAULT_DB, FALLBACK_DB

TOOL_REPORT = """
WITH attempts AS (
    SELECT *, COALESCE(request_id, id) AS call_id FROM llm_usage_ledger WHERE date_utc >= ?
), requests AS (
    SELECT tool_name, call_id, MAX(used_llm) AS used_llm, MAX(cache_hit) AS cache_hit,
        MAX(success) AS success, SUM(input_tokens) AS input_tokens, SUM(output_tokens) AS output_tokens,
        SUM(cached_tokens) AS cached_tokens, SUM(estimated_cost_usd) AS cost, SUM(reference_cost_usd) AS reference,
        MAX(latency_ms) AS latency_ms
    FROM attempts GROUP BY tool_name, call_id
)
SELECT tool_name, COUNT(*), SUM(used_llm), SUM(cache_hit),
    100.0 * AVG(cache_hit), 100.0 * AVG(success), SUM(input_tokens), SUM(output_tokens), SUM(cached_tokens),
    SUM(cost), SUM(reference), AVG(latency_ms)
FROM requests GROUP BY tool_name ORDER BY tool_name
"""
MODEL_REPORT = """
SELECT provider, model, COUNT(*), SUM(success), SUM(input_tokens), SUM(output_tokens),
    SUM(cached_tokens), SUM(estimated_cost_usd), SUM(reference_cost_usd), AVG(latency_ms)
FROM llm_usage_ledger WHERE date_utc >= ? AND used_llm = 1
GROUP BY provider, model ORDER BY provider, model
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--days", type=int, default=7, help="Number of UTC calendar days including today")
    parser.add_argument("--db", default=os.environ.get("NOTCHMUSE_TOOLS_DB"))
    args = parser.parse_args()
    if not 1 <= args.days <= 36500:
        parser.error("--days must be between 1 and 36500")
    path = Path(args.db or (DEFAULT_DB if Path(DEFAULT_DB).exists() else FALLBACK_DB)).resolve()
    since = (datetime.now(timezone.utc).date() - timedelta(days=args.days - 1)).isoformat()
    try:
        with closing(sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)) as db:
            tools = db.execute(TOOL_REPORT, (since,)).fetchall()
            models = db.execute(MODEL_REPORT, (since,)).fetchall()
    except sqlite3.Error:
        parser.exit(1, "Could not read the NotchMuse tools usage ledger.\n")
    print(f"UTC since {since}")
    print("Tool                         Calls  LLM  Cache    Hit%    OK%     Input    Output   Cached  Estimated USD  Reference USD   Avg ms")
    for name, calls, llm, cache, hits, ok, inp, out, cached, cost, ref, ms in tools:
        print(f"{name:28} {calls:5} {llm:4} {cache:6} {hits:6.1f}% {ok:6.1f}% {inp:8} {out:8} {cached:8} ${cost:13.6f} ${ref:13.6f} {ms:8.1f}")
    print("\nProvider / model                    Attempts  OK     Input    Output   Cached  Estimated USD  Reference USD   Avg ms")
    for provider, model, calls, ok, inp, out, cached, cost, ref, ms in models:
        print(f"{provider + ' / ' + model:36} {calls:8} {ok:4} {inp:8} {out:8} {cached:8} ${cost:13.6f} ${ref:13.6f} {ms:8.1f}")


if __name__ == "__main__":
    main()
