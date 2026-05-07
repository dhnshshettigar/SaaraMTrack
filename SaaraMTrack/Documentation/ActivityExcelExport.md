# Activity Excel Export Feature

## Overview
Export activity reports to Excel format (.xls) with one click.

## Features

### ? What's Included in Export

**Columns Exported:**
1. **Activity ID** - Unique identifier
2. **Lead Name** - Associated lead/customer
3. **Activity Date** - When activity occurred
4. **Lead Status** - Current status (New, Follow-up, Order, etc.)
5. **Details** - Customer notes/activity details
6. **Next Action** - Planned next steps
7. **Next Action Date** - Scheduled follow-up date
8. **Created By** - User who created the activity
9. **Created Date** - Timestamp of creation

### ?? Export Format

- **File Type:** Microsoft Excel (.xls)
- **File Name Pattern:** `Activities_{LeadName}_{yyyyMMdd_HHmmss}.xls`
  - Example: `Activities_ABC_Company_20241203_143025.xls`

### ?? Styling

- **Header Row:** Blue background (#4472C4) with white bold text
- **Data Rows:** White background with left-aligned text
- **Date Format:** `dd-MMM-yyyy` (e.g., 03-Dec-2024)
- **DateTime Format:** `dd-MMM-yyyy HH:mm` (e.g., 03-Dec-2024 14:30)

## How to Use

### From Activity List Page

1. **Navigate** to a lead's activity page
2. **Click** the "Export to Excel" button (green button with Excel icon)
3. **Download** starts automatically
4. **Open** the file in Microsoft Excel, LibreOffice Calc, or Google Sheets

### Button Location

The export button is located at the top-right of the Activities page, next to the "New Activity" button.

## Technical Implementation

### Controller Method

```csharp
public ActionResult ExportToExcel(int? leadId)
```

**Technology Used:**
- **System.Web.UI.WebControls.GridView** - For data grid generation
- **System.Data.DataTable** - For data structure
- **HtmlTextWriter** - For rendering HTML to Excel format

**Process:**
1. Fetch activity data from database
2. Build DataTable with formatted data
3. Bind data to GridView
4. Apply styling to header and rows
5. Render to Excel format
6. Send file to browser for download

### Route

```
/Activity/ExportToExcel?leadId={leadId}
```

**Parameters:**
- `leadId` (required) - The ID of the lead whose activities to export

## Sample Output

```
Activity ID | Lead Name    | Activity Date | Lead Status | Details         | Next Action      | Next Action Date | Created By | Created Date
1           | ABC Company  | 01-Dec-2024   | Follow-up   | Called customer | Send quotation   | 05-Dec-2024     | John Doe   | 01-Dec-2024 10:30
2           | ABC Company  | 28-Nov-2024   | Order       | Received order  | Schedule delivery| 30-Nov-2024     | Jane Smith | 28-Nov-2024 15:45
```

## Benefits

? **Quick Reporting** - Export data with one click
? **Offline Analysis** - Work with data in Excel
? **Data Sharing** - Easy to email or share
? **Professional Format** - Pre-styled and ready to use
? **Timestamped** - Files include export timestamp
? **Lead-Specific** - Export only relevant activities

## File Size Considerations

- **Small Datasets** (< 100 activities): Instant download
- **Medium Datasets** (100-1000 activities): 1-2 seconds
- **Large Datasets** (> 1000 activities): May take several seconds

## Browser Compatibility

? **Chrome** - Full support
? **Firefox** - Full support
? **Edge** - Full support
? **Safari** - Full support
? **Internet Explorer 11** - Full support

## Security

- **Authentication Required** - User must be logged in
- **Authorization Check** - Session validation enforced
- **Lead Access Control** - Only exports for valid leadId

## Troubleshooting

### Issue: "Download not starting"
**Solution:** Check if pop-up blocker is enabled; allow downloads from the site

### Issue: "Empty file downloaded"
**Solution:** Verify the lead has activities; check database connection

### Issue: "Excel file won't open"
**Solution:** 
- Ensure Excel is installed or use LibreOffice/Google Sheets
- File uses older .xls format (compatible with Excel 97-2003+)

### Issue: "Data appears incorrect"
**Solution:** Refresh the activity page before exporting; verify lead ID in URL

## Future Enhancements

?? **Potential Improvements:**
- Export to modern .xlsx format (requires EPPlus or ClosedXML library)
- Export all leads' activities (not just one lead)
- Custom date range filtering
- Column selection option
- Chart/graph generation
- PDF export option

## Code Example

### Usage in View

```html
<a href="/Activity/ExportToExcel?leadId=@ViewBag.LeadId" class="btn btn-success btn-sm">
    <svg>...</svg>
    Export to Excel
</a>
```

### Controller Implementation

```csharp
// Fetch data
DataTable dt = new DataTable("Activities");
// ... add columns and rows ...

// Create GridView
var grid = new GridView();
grid.DataSource = dt;
grid.DataBind();

// Style header
grid.HeaderRow.Style.Add("background-color", "#4472C4");
grid.HeaderRow.Style.Add("color", "#FFFFFF");

// Send as Excel file
Response.ContentType = "application/vnd.ms-excel";
Response.AddHeader("content-disposition", "attachment;filename=...");
```

## Related Features

- **Activity List View** - Main page with export button
- **Activity Create/Edit** - Forms to add/modify activities
- **Activity Images** - View image gallery (not included in Excel export)

## Notes

?? **Important:**
- Images are **not included** in the Excel export
- Only displays image count in the "Images" column
- To view images, use the web interface or download individually

?? **Best Practice:**
- Export regularly for backup purposes
- Use exports for offline reports and presentations
- Keep exported files organized by date/lead

---

**Last Updated:** December 2024
**Feature Status:** ? Active
**Supported Formats:** .xls (Excel 97-2003)
