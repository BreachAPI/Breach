#!/bin/bash
shopt -s nullglob

build_dir="./bin"

out_dir="$build_dir/output"
bin_dir="$out_dir/Breach/Bin"
lib_dir="$out_dir/Breach/Lib"
patch_dir="$out_dir/Breach/Patch"
install_dir="$out_dir/Breach/Install"
ref_dir="$out_dir/Breach/Ref"
mod_dir="$out_dir/Mods"

dotnet publish src/MiniInstaller/ --nologo --framework net462 --configuration Release --output "$build_dir/installer"
dotnet publish src/API/ --nologo --framework net462 --configuration Release --output "$build_dir/api"
dotnet publish src/AxiomVerge.Breach.mm/ --nologo --framework net462 --configuration Release --output "$build_dir/patch"

rm -rf "$out_dir"

mkdir -p "$patch_dir"
# move patches to Patch/ directory
for entry in "$build_dir/patch"/*.mm.*
do
  filename=$(basename "$entry")
  mv "$entry" "$patch_dir/$filename"
done

mkdir -p "$lib_dir"
# move patch dependencies to Lib/ directory
for entry in "$build_dir/patch"/*
do
  filename=$(basename "$entry")
  mv "$entry" "$lib_dir/$filename"
done

# remove duplicate dependencies from build/api/
for entry in "$patch_dir"/* "$lib_dir"/*
do
  filename=$(basename "$entry")
  remove="$build_dir/api/$filename"
  [ -f "$remove" ] || continue
  rm "$remove"
done

mkdir -p "$bin_dir"
# move api executable & config to Bin/ directory
for entry in "$build_dir/api"/*Breach*
do
  filename=$(basename "$entry")
  mv "$entry" "$bin_dir/$filename"
done

# move api dependencies to Lib/ directory
for entry in "$build_dir/api"/*
do
  filename=$(basename "$entry")
  mv "$entry" "$lib_dir/$filename"
done

# remove duplicate dependencies from build/installer/
for entry in "$patch_dir"/* "$lib_dir"/* "$bin_dir"/*
do
  filename=$(basename "$entry")
  remove="$build_dir/installer/$filename"
  [ -f "$remove" ] || continue
  rm "$remove"
done

mkdir -p "$install_dir"
# move installer-exclusive files to Install/ directory
for entry in "$build_dir/installer"/*
do
  filename=$(basename "$entry")
  mv "$entry" "$install_dir/$filename"
done

mkdir -p "$ref_dir"
mkdir -p "$mod_dir"
