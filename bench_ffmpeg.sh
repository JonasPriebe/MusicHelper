#!/usr/bin/env bash
#
# convert_bench.sh — batch-convert all .flac files in SRC_DIR to .m4a in DST_DIR,
# using the same ffmpeg flags as FfMpegConverterAac, and report throughput.
#
# Usage: ./convert_bench.sh <src_dir> <dst_dir> [parallel_jobs]

set -euo pipefail

SRC_DIR="${1:?Usage: $0 <src_dir> <dst_dir> [parallel_jobs]}"
DST_DIR="${2:?Usage: $0 <src_dir> <dst_dir> [parallel_jobs]}"
JOBS="${3:-$(nproc)}"

SRC_DIR="${SRC_DIR%/}"

mkdir -p "$DST_DIR"

convert_one() {
    local src="$1"
    local rel="${src#"$SRC_DIR"/}"
    local dest="$DST_DIR/${rel%.*}.m4a"

    mkdir -p "$(dirname "$dest")"

    if [[ -f "$dest" ]]; then
        return 0
    fi

    ffmpeg -y -loglevel error -i "$src" \
        -f ipod \
        -c:a aac \
        -b:a 256k \
        -aac_pns 0 \
        -ar 44100 \
        -map 0:a:0 \
        -map 0:v:0? \
        -c:v copy \
        -disposition:v attached_pic \
        -map_metadata 0 \
        -threads 1 \
        "$dest"
}
export -f convert_one
export SRC_DIR DST_DIR

echo "Scanning $SRC_DIR for .flac files..."

total_files=$(find "$SRC_DIR" -type f -iname '*.flac' -print0 | grep -zc .)

if [[ "$total_files" -eq 0 ]]; then
    echo "No .flac files found."
    exit 0
fi

total_bytes=$(find "$SRC_DIR" -type f -iname '*.flac' -print0 | du -cb --files0-from=- | tail -1 | cut -f1)

echo "Found $total_files files ($((total_bytes / 1000000)) MB), converting with $JOBS parallel job(s)..."

start=$(date +%s.%N)

find "$SRC_DIR" -type f -iname '*.flac' -print0 | \
    xargs -0 -P "$JOBS" -I{} bash -c 'convert_one "$@"' _ {}

end=$(date +%s.%N)

output_files=$(find "$DST_DIR" -type f -iname '*.m4a' -print0 | grep -zc .)

elapsed=$(awk -v s="$start" -v e="$end" 'BEGIN { printf "%.3f", e - s }')
files_per_sec=$(awk -v f="$total_files" -v el="$elapsed" 'BEGIN { printf "%.2f", f / el }')
mb_per_sec=$(awk -v b="$total_bytes" -v el="$elapsed" 'BEGIN { printf "%.2f", (b / 1000000) / el }')

echo "----"
echo "Source files:      $total_files"
echo "Output .m4a files: $output_files (in $DST_DIR, includes any pre-existing)"
if [[ "$output_files" -lt "$total_files" ]]; then
    echo "WARNING: output count is less than source count — some conversions likely failed or were skipped."
fi
echo "Converted $total_files files ($((total_bytes / 1000000)) MB) in ${elapsed}s"
echo "Throughput: $files_per_sec files/sec, $mb_per_sec MB/sec"