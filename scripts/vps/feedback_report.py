"""Report and retry persisted website feedback."""

import argparse
import csv
from contextlib import closing
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import sqlite3
import sys
from urllib.parse import quote

from feedback_ingest import DEFAULT_FEEDBACK_DB, deliver_pending_once


REPORT_FIELDS = (
    "id",
    "ts_utc",
    "project_name",
    "tool_name",
    "source_page",
    "page_url",
    "lang",
    "placement",
    "search_state",
    "feedback_type",
    "message",
    "translated_zh",
    "duplicate_hits",
    "feishu_status",
)


def _db_path(value):
    return value or os.environ.get("NOTCHMUSE_FEEDBACK_DB") or DEFAULT_FEEDBACK_DB


def _readonly_connect(path):
    uri = f"file:{quote(str(Path(path).resolve()), safe='/')}?mode=ro"
    return sqlite3.connect(uri, uri=True, timeout=10)


def _where(args):
    values = []
    conditions = ["created_at >= ?"]
    cutoff = datetime.now(timezone.utc).timestamp() - args.days * 86400
    values.append(cutoff)

    if args.tool:
        conditions.append("tool_name = ?")
        values.append(args.tool)
    if args.type:
        conditions.append("feedback_type = ?")
        values.append(args.type)

    return " AND ".join(conditions), values


def _rows(path, args):
    where, values = _where(args)
    columns = ", ".join(REPORT_FIELDS)
    with closing(_readonly_connect(path)) as db:
        return db.execute(
            f"""
            SELECT {columns}
            FROM feedback_items
            WHERE {where}
            ORDER BY id DESC
            """,
            values,
        ).fetchall()


def _retry_failed(path):
    with closing(sqlite3.connect(path, timeout=10)) as db, db:
        db.execute(
            """
            UPDATE feedback_items
            SET feishu_status = 'pending', feishu_attempts = 0,
                feishu_last_error = '', next_retry_at = ?
            WHERE feishu_status = 'failed'
            """,
            (datetime.now(timezone.utc).timestamp(),),
        )
    return deliver_pending_once(path)


def _summary(path, args):
    where, values = _where(args)
    with closing(_readonly_connect(path)) as db:
        total = db.execute(
            f"SELECT COUNT(*) FROM feedback_items WHERE {where}",
            values,
        ).fetchone()[0]
        duplicate_hits = db.execute(
            f"SELECT COALESCE(SUM(duplicate_hits), 0) FROM feedback_items WHERE {where}",
            values,
        ).fetchone()[0]

        by_type = db.execute(
            f"""
            SELECT feedback_type, COUNT(*)
            FROM feedback_items
            WHERE {where}
            GROUP BY feedback_type
            ORDER BY COUNT(*) DESC, feedback_type
            """,
            values,
        ).fetchall()
        by_tool_page = db.execute(
            f"""
            SELECT tool_name, source_page, COUNT(*)
            FROM feedback_items
            WHERE {where}
            GROUP BY tool_name, source_page
            ORDER BY COUNT(*) DESC, tool_name, source_page
            """,
            values,
        ).fetchall()
        by_status = db.execute(
            f"""
            SELECT feishu_status, COUNT(*)
            FROM feedback_items
            WHERE {where}
            GROUP BY feishu_status
            ORDER BY feishu_status
            """,
            values,
        ).fetchall()
        recent = db.execute(
            f"""
            SELECT id, ts_utc, tool_name, source_page, feedback_type, message
            FROM feedback_items
            WHERE {where} AND message <> ''
            ORDER BY id DESC
            LIMIT 20
            """,
            values,
        ).fetchall()

    print(f"总条数: {total}")
    print(f"去重累计次数: {duplicate_hits}")

    print("\n按反馈类型")
    for feedback_type, count in by_type:
        print(f"  {feedback_type}: {count}")

    print("\n按工具/页面")
    for tool_name, source_page, count in by_tool_page:
        print(f"  {tool_name} {source_page}: {count}")

    print("\n飞书投递状态")
    for status, count in by_status:
        print(f"  {status}: {count}")

    print("\n最近 20 条有文字说明的反馈")
    for row in recent:
        message = " ".join(row[5].split())
        if len(message) > 160:
            message = message[:157] + "..."
        print(
            f"  #{row[0]} {row[1]} {row[2]} {row[3]} "
            f"{row[4]} {message}"
        )


def _jsonl(rows):
    for row in rows:
        print(json.dumps(dict(zip(REPORT_FIELDS, row)), ensure_ascii=False))


def _csv(rows):
    writer = csv.writer(sys.stdout)
    writer.writerow(REPORT_FIELDS)
    writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description="Report NotchMuse website feedback")
    parser.add_argument("--days", type=int, default=7)
    parser.add_argument("--tool", default="")
    parser.add_argument("--type", default="")
    parser.add_argument("--db", default="")
    parser.add_argument(
        "--format",
        choices=("summary", "jsonl", "csv"),
        default="summary",
    )
    parser.add_argument("--retry-failed", action="store_true")
    args = parser.parse_args()

    if not 1 <= args.days <= 36500:
        parser.error("--days must be between 1 and 36500")

    path = _db_path(args.db)
    if args.retry_failed:
        count = _retry_failed(path)
        print(f"已处理失败投递记录: {count}", file=sys.stderr)

    if args.format == "summary":
        _summary(path, args)
        return

    rows = _rows(path, args)
    if args.format == "jsonl":
        _jsonl(rows)
    else:
        _csv(rows)


if __name__ == "__main__":
    main()
