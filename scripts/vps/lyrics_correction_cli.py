"""Local-only review console. Set NOTCHMUSE_CORRECTIONS_DB to select a private database."""
import argparse
import json
import lyrics_correction_store as store


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="action", required=True)
    readers = {"list-pending": store.pending, "cluster": store.cluster, "export-public": store.export_public}
    for name in readers:
        commands.add_parser(name)
    for name, fields in {"verify": ["id", "evidence", "reviewer"], "reject": ["id", "reason"],
                         "revoke": ["key", "reason"], "rollback": ["version"]}.items():
        command = commands.add_parser(name)
        for field in fields:
            command.add_argument("--" + field, required=True, type=int if field in ("id", "version") else str)
    args = parser.parse_args()
    try:
        result = readers[args.action]() if args.action in readers else store.review(**vars(args))
    except ValueError as error:
        parser.error(str(error))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
