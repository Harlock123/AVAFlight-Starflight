#!/usr/bin/env python3
"""Checks a published single-file program: the files named must be packed inside it, built for the same machine
as the program (an x64 library in an arm64 program won't load), and nothing but the program (and debug symbols)
may sit beside it.

    tools/check_single_file.py publish/win-x64/AVAFlight.exe soft_oal.dll

Reads the bundle's manifest as the .NET host does (format 2 and up): the 8 bytes before the bundle signature
give the manifest's offset; each entry is offset, size, compressed size (format 6), type and a path.
"""
import os, struct, sys, zlib

SIGNATURE = bytes.fromhex("8b1202b96a612038727b930214d7a03213f5b9e6efae3318ee3b2dce24b36aae")
# Beside the program is fine: debug symbols the SDK leaves for native libraries it packed.
ALLOWED_BESIDE = (".pdb", ".dbg", ".dwarf")


def read_string(data, pos):
    length, shift = 0, 0
    while True:
        byte = data[pos]; pos += 1
        length |= (byte & 0x7F) << shift; shift += 7
        if byte < 0x80:
            return data[pos:pos + length].decode("utf-8"), pos + length


def machine(data, at=0):
    """The machine an ELF, PE or Mach-O file is for, from its header; None for anything else."""
    head = data[at:at + 4]
    if head == b"\x7fELF":
        return "elf-%d" % struct.unpack_from("<H", data, at + 18)[0]
    if head[:2] == b"MZ":
        pe = at + struct.unpack_from("<I", data, at + 0x3C)[0]
        return "pe-%#x" % struct.unpack_from("<H", data, pe + 4)[0]
    if head in (b"\xcf\xfa\xed\xfe", b"\xce\xfa\xed\xfe"):
        return "macho-%#x" % struct.unpack_from("<I", data, at + 4)[0]
    return None


def bundled_files(path):
    data = open(path, "rb").read()
    at = data.find(SIGNATURE)
    if at < 8:
        sys.exit(f"{path} is not a single-file bundle")
    pos = struct.unpack_from("<q", data, at - 8)[0]
    major, _minor, count = struct.unpack_from("<IIi", data, pos); pos += 12
    _bundle_id, pos = read_string(data, pos)
    if major >= 2:
        pos += 4 * 8 + 8  # deps.json and runtimeconfig.json offset and size, flags
    files = {}
    for _ in range(count):
        offset, _size = struct.unpack_from("<qq", data, pos)
        compressed = struct.unpack_from("<q", data, pos + 16)[0] if major >= 6 else 0
        pos += 8 * (3 if major >= 6 else 2) + 1
        name, pos = read_string(data, pos)
        # A compressed file (EnableCompressionInSingleFile) is raw deflate: unpacking its start gives the header.
        head = zlib.decompressobj(-15).decompress(data[offset:offset + compressed], 4096) if compressed else None
        files[name] = machine(head) if compressed else machine(data, offset)
    return files, machine(data)


def main():
    program, wanted = sys.argv[1], sys.argv[2:]
    names, program_machine = bundled_files(program)
    failed = False
    for name in wanted:
        if name in names and names[name] not in (None, program_machine):
            print(f"::error::{name} is built for {names[name]}, but {program} for {program_machine}"); failed = True
        elif name in names:
            print(f"{name}: packed inside {os.path.basename(program)} ({names[name] or 'not a native library'})")
        else:
            print(f"::error::{name} is not packed inside {program}"); failed = True
    folder = os.path.dirname(program) or "."
    for entry in sorted(os.listdir(folder)):
        if entry != os.path.basename(program) and not entry.endswith(ALLOWED_BESIDE):
            print(f"::error::{entry} sits beside {os.path.basename(program)}: it should be packed inside"); failed = True
    print(f"{len(names)} files packed inside {os.path.basename(program)}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
