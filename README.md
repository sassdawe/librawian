# librawian

Scan book barcodes with a webcam and put ISBNs into your **already-open Excel
workbook**, alongside the book details you have captured. No online lookup or
upload is involved.

## Install and run

**Windows only.** Requires Windows 10/11 (x64), the .NET 10 Desktop Runtime, a
webcam, and desktop Microsoft Excel for live insertion (Excel Online is not
supported). Clipboard mode works without Excel.

Build and run from a checkout with the .NET 10 SDK:

```powershell
dotnet run --project src/Librawian
```

Or publish a standalone folder: `dotnet publish src/Librawian -c Release`.
Enable desktop camera access in Windows Settings → Privacy & security → Camera.
No Excel add-in is required.

## Scan into your existing book list

1. Open your workbook in desktop Excel. Select **one empty ISBN cell** next to
   the first book's existing details.
2. Launch Librawian, select **Excel**, and click **Use selected Excel cell**.
   Check the displayed workbook, sheet, row, and column before starting.
   If several Excel instances are running, close the others to avoid ambiguity.
3. Click **Start** (camera index `0` is the default; try `1` for another camera).
   Hold a single book's **978/979 EAN-13 barcode** clearly in view with good
   lighting. The preview and status show progress; a successful scan beeps.
4. Each valid new ISBN is written as text, then the destination moves down one
   row in the **same column and worksheet**. Scan books in the same order as
   your existing rows. Changing Excel's selection does not redirect scanning.
5. Click **Stop** before changing destination, sorting, filtering, or editing the
   list. Select another cell and reconnect to skip a populated row or correct
   alignment. **Save the workbook yourself in Excel** when finished.

Existing values, formulas (even those displaying blank), and merged cells are
never overwritten. A write/camera error stops scanning and shows the reason;
the destination row advances only after a successful write. A closed, busy,
read-only, or protected workbook may require fixing the problem and reconnecting.
Use an unfiltered, unmerged ISBN column, with one existing book per row.

Repeated frames of the same ISBN are ignored, including after Stop/Start.
For consecutive copies of the same edition, click **Allow same ISBN again**
only when ready to fill the next row. Multiple distinct book barcodes in one
frame are ignored; show just one. Retail barcodes, invalid checksums, ISBN-10
text, and 9790 music identifiers are not accepted.

**Clipboard mode** needs no Excel: each new ISBN replaces the
clipboard, without writing to Excel or advancing a spreadsheet selection.
Paste each scan before showing the next book. The last ISBN is also displayed
in a selectable text field.

## Development checks

```sh
dotnet test tests/Librawian.Tests
```

Core (ISBN, repeat suppression) and Excel write-rule tests need no camera or
Excel and run on any OS. The WPF app builds on Windows (or elsewhere with
`EnableWindowsTargeting`); camera capture and live Excel insertion must be
checked on a Windows machine.
