"""Deterministic checker for the Skyline Tower naming convention (see ../SKILL.md).
Usage: python check_names.py names.txt   (one file name per line)
"""
import re, sys

PROJECT = {"SKT"}
ORIG = {"BMR": {"A", "Z"}, "SPC": {"S"}, "HVC": {"M", "E", "P"}}
VOLUME = {"ZZ", "T1", "T2", "PD"}
LEVEL = {"B2", "B1", "GF", "RF", "ZZ"} | {f"{i:02d}" for i in range(1, 31)}
TYPE_EXT = {"M3": {"rvt", "ifc"}, "DR": {"pdf"}, "SH": {"xlsx"}, "RP": {"docx", "pdf"}, "SP": {"docx", "pdf"}}
ROLE = {"A", "S", "M", "E", "P", "Z"}


def check(filename):
    problems = []
    if "." not in filename:
        return ["no file extension"]
    name, ext = filename.rsplit(".", 1)
    if name != name.upper():
        problems.append("not uppercase")
    if re.search(r"[_ .]", name):
        problems.append("separator other than hyphen")
    fields = re.split(r"[-_ ]", name.upper())
    if len(fields) != 7:
        return problems + [f"{len(fields)} fields, need 7"]
    p, o, v, l, t, r, n = fields
    if p not in PROJECT: problems.append(f"project {p} not allowed")
    if o not in ORIG: problems.append(f"originator {o} not allowed")
    if v not in VOLUME: problems.append(f"volume {v} not allowed")
    if l not in LEVEL: problems.append(f"level {l} not allowed")
    if t not in TYPE_EXT: problems.append(f"type {t} not allowed")
    if r not in ROLE: problems.append(f"role {r} not allowed")
    elif o in ORIG and r not in ORIG[o]: problems.append(f"originator {o} cannot use role {r}")
    if not re.fullmatch(r"\d{4}", n) or n == "0000": problems.append(f"number {n} must be 4 digits")
    if t in TYPE_EXT and ext.lower() not in TYPE_EXT[t]: problems.append(f".{ext} does not match type {t}")
    return problems


if __name__ == "__main__":
    for i, line in enumerate(open(sys.argv[1], encoding="utf-8").read().split(), 1):
        pr = check(line)
        print(f"{i} | VALID" if not pr else f"{i} | INVALID | " + "; ".join(pr))
