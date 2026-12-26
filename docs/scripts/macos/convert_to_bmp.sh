#!/bin/bash

cd ../../../

# 📦 Base directory
BASE_DIR="."

# 🎨 Colors for output
GREEN="\033[0;32m"
RED="\033[0;31m"
NC="\033[0m" # No color

# 🧭 Find image files (png, jpg, jpeg, bmp)
find "$BASE_DIR" -type f \( -iname "*.png" -o -iname "*.jpg" -o -iname "*.jpeg" -o -iname "*.bmp" \) | while read -r file; do
    dir=$(dirname "$file")
    name=$(basename "$file")
    base="${name%.*}"
    output="$dir/$base.bmp"

    # Original size in KB
    size_orig=$(du -k "$file" | cut -f1)

    # Convert with ImageMagick → BMP with RLE compression and 8-bit depth
    magick "$file" -colors 8 -compress RLE "$output" 2>/dev/null

    # Verify it was created correctly
    if [ ! -f "$output" ]; then
        echo "⚠️ Error converting $file"
        continue
    fi

    # New size in KB
    size_new=$(du -k "$output" | cut -f1)

    # Calculate reduction percentage
    if [ "$size_orig" -gt 0 ]; then
        reduction=$((100 * (size_orig - size_new) / size_orig))
    else
        reduction=0
    fi

    # Show results in color
    if [ "$size_new" -lt "$size_orig" ]; then
        echo -e "🖼️  $file → ${GREEN}${reduction}% reduction${NC}"
    else
        echo -e "🖼️  $file → ${RED}+${reduction#-}% increase${NC}"
    fi

    echo "   ➜ Original: ${size_orig} KB"
    echo "   ➜ New BMP: ${size_new} KB"

    # Delete original (only if it is not the same file)
    if [ "$file" != "$output" ]; then
        rm "$file"
        echo "   ❌ Original file deleted."
    else
        echo "   🔄 BMP rewritten with compression."
    fi

    echo "----------------------------------------"
done

echo "✅ Conversion completed in all subdirectories of '$BASE_DIR'."
