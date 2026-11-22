#!/usr/bin/env python3
"""Types text into the QEMU guest via the monitor's sendkey, mapped for a German (QWERTZ) Windows layout.

Usage: vmtype.py "text"      (\n in text = Enter)
       vmtype.py --key meta_l-r   (raw sendkey combo)
"""
import socket
import sys
import time

SOCK = "/run/shm/monitor.sock"

SHIFT_DIGITS = {"!": "1", '"': "2", "§": "3", "$": "4", "%": "5", "&": "6", "/": "7", "(": "8", ")": "9", "=": "0"}
ALTGR = {"{": "7", "[": "8", "]": "9", "}": "0", "\\": "minus", "@": "q", "€": "e", "~": "bracket_right", "|": "less"}
PLAIN = {
    " ": "spc", "\n": "ret", "\t": "tab",
    "ß": "minus", "ü": "bracket_left", "+": "bracket_right", "ö": "semicolon", "ä": "apostrophe",
    "#": "backslash", ",": "comma", ".": "dot", "-": "slash", "<": "less",
}
SHIFTED = {
    "?": "minus", "Ü": "bracket_left", "*": "bracket_right", "Ö": "semicolon", "Ä": "apostrophe",
    "'": "backslash", ";": "comma", ":": "dot", "_": "slash", ">": "less",
}


def combo(ch):
    if "a" <= ch <= "z":
        return {"y": "z", "z": "y"}.get(ch, ch)
    if "A" <= ch <= "Z":
        low = ch.lower()
        return "shift-" + {"y": "z", "z": "y"}.get(low, low)
    if ch.isdigit():
        return ch
    if ch in PLAIN:
        return PLAIN[ch]
    if ch in SHIFTED:
        return "shift-" + SHIFTED[ch]
    if ch in SHIFT_DIGITS:
        return "shift-" + SHIFT_DIGITS[ch]
    if ch in ALTGR:
        return "ctrl-alt-" + ALTGR[ch]
    raise SystemExit(f"cannot type {ch!r}")


def main():
    args = sys.argv[1:]
    if args and args[0] == "--key":
        keys = args[1:]
    else:
        text = " ".join(args).replace("\\n", "\n") if args else sys.stdin.read()
        keys = [combo(c) for c in text]
    s = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
    s.connect(SOCK)
    s.settimeout(0.2)
    for k in keys:
        s.sendall(f"sendkey {k}\n".encode())
        time.sleep(0.03)
        try:
            s.recv(4096)
        except socket.timeout:
            pass
    s.close()


if __name__ == "__main__":
    main()
