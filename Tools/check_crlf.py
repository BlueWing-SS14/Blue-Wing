#!/usr/bin/env python3

import os
import subprocess


def main() -> int:
    # Let Git scan tracked text files. NUL delimiters preserve the exact paths.
    result = subprocess.run(["git", "grep", "-Ilz", "-e", "\r$"], stdout=subprocess.PIPE)
    if result.returncode == 1:  # No matches.
        return 0
    result.check_returncode()

    failed = False
    for path in result.stdout.split(b"\0"):
        if not path:
            continue

        # A lone CR at EOF also matches Git's end-of-line anchor.
        with open(path, "rb") as file:
            if not any(line.endswith(b"\r\n") for line in file):
                continue

        name = os.fsdecode(path).replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")
        annotation = name.replace(":", "%3A").replace(",", "%2C")
        print(f"::error file={annotation},title=CRLF line endings::Save '{name}' with LF line endings.")
        failed = True

    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
