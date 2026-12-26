# Allegory
Rename photos in chronological order. This will assist when photos come from multiple sources (authors). Will include the author name in the file rename.

Possible re-names of application

**agora** - easy, quick.
noun, (in ancient Greece) a public open space used for assemblies and markets.

**allegory** - longer, but more fun
noun, a story, poem, or picture that can be interpreted to reveal a hidden meaning, typically a moral or political one

## Usage

No parameters
Prompts for the folder and options. If `_AUTHORS.txt` is missing, the application creates it and exits so it can be reviewed before processing.

By default, the application writes an audit CSV (`_ImageFileAudit*.csv`) during startup using the same metadata scan as author detection.

`-noaudit`
Skips writing the audit CSV file.

`-go`
Make filename changes.

`-undo`
Will restore file name to original. This removes the ordering number prefix and author postfix.

## `_AUTHORS.txt`

`_AUTHORS.txt` maps detected photo and video naming patterns to authors. The application creates this file automatically when it does not exist in the selected folder. It scans the folder (not subfolders) for `.jpg`, `.jpeg`, `.png`, `.heic`, and `.mov` files, reads camera model metadata when available, and groups files by naming pattern + camera model. A large numeric gap (more than 1000) within one pattern/model stream is treated as a separate author group.

The file contains one CSV row per detected author group:

```text
filename-without-extension, AuthorName, CameraModel
```

The first column is a filter based on the first filename in the detected group. The second column is the author name. The third column is the camera model used for that group. When a file has no model metadata, the generator falls back to `Unknown` (or copies the model from a matching base filename when available). For example:

```text
IMG_6955, Joe, iPhone 15 Pro
DSC07898, Jane, 
P0001234, Camera4, 
```

The generated author names are starting guesses. The application uses recognized filename conventions to suggest names such as `Apple1`, `Sony1`, or `Canon1`; unknown groups are named `Author1`, `Author2`, and so on. Replace these values with the actual author names before processing.

During processing, Allegory uses the filter prefix and closest numeric value to match each file to a row. Rows are read until the first blank line. A header or extra prose should not be placed above or between the CSV rows. If `_AUTHORS.txt` is missing, the reader can fall back to `AUTHORS.txt`, although the application normally creates `_AUTHORS.txt`.

After creating or editing `_AUTHORS.txt`, run Allegory again. Use `-go` to rename files, or `-undo` to revert prior renames.

## Testing

1) Start with the default run to generate `_ImageFileAudit*.csv` and review output.
2) Make the renames with -go
3) Undo the renames wtih -undo

## Development

Magick.NET-Q8-x64 - used for EXIF extraction
MetadataExtractor - for QuickTime Date extraction

## Build

### Release build

> dotnet build -c Release

or

> dotnet build Allegory.csproj -c Release

then

> bin\Release\net8.0\Allegory.exe "D:\Pictures\2026_08_02 Marcelo Juliana RMNP"

## TOOD

Bug: Mexico videos have odd dates, needs further review.

Start program, shoul identify how many 'user' images there are.
