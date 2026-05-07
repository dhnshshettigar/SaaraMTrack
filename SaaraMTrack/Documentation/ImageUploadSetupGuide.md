# Quick Setup Guide for Activity Image Upload

## Step-by-Step Setup Instructions

### 1. Database Update (REQUIRED)
Before using the image upload feature, you must update your database:

1. Open SQL Server Management Studio (SSMS)
2. Connect to your database server
3. Open the file: `SaaraMTrack\Database\AddImagesColumnToActivities.sql`
4. Replace `[YourDatabaseName]` with your actual database name
5. Execute the script

Or run this command directly:
```sql
ALTER TABLE [dbo].[Activities]
ADD [Images] NVARCHAR(MAX) NULL;
```

### 2. Verify Upload Directory
The application will automatically create the directory `~/Uploads/ActivityImages/` when the first image is uploaded. No manual action needed.

### 3. Test the Feature

#### Test Creating Activity with Images:
1. Run the application
2. Navigate to a Lead's activities (Lead ? Activities)
3. Click "+ New Activity"
4. Fill in the required fields
5. Click "Upload Images" field
6. Select one or multiple image files
7. Click "Save"
8. Verify images appear in the activity list

#### Test Editing Activity and Adding Images:
1. Navigate to an existing activity
2. Click Edit from the action menu
3. Scroll to "Existing Images" to see current images
4. Use "Add More Images" to upload additional images
5. Click "Update"
6. Verify new images are added to existing ones

### 4. Verify Images Display
In the Activities list:
- Images should appear as small thumbnails (60x60px)
- Click any image to open full size in a new tab
- Multiple images appear side-by-side

## Troubleshooting

### Images not uploading?
- Check that the form has `enctype="multipart/form-data"` attribute
- Verify the `~/Uploads/ActivityImages/` directory has write permissions
- Check browser console for JavaScript errors

### Images not displaying?
- Verify images were saved to `~/Uploads/ActivityImages/`
- Check database to confirm Images column has comma-separated filenames
- Verify IIS has proper MIME types configured for image files

### Database errors?
- Ensure the Images column was added successfully
- Check that the column type is NVARCHAR(MAX)
- Verify database connection string is correct

## File Size Recommendations
While there's no hard limit currently implemented, consider:
- Keep individual image files under 5MB for better performance
- Limit to 5-10 images per activity for optimal page load times
- Use JPG format for photos, PNG for screenshots with text

## Future Enhancements (Optional)
Consider adding:
- Image compression on upload
- Maximum file size validation
- Maximum number of images per activity
- Delete individual images functionality
- Image preview before upload
- Drag-and-drop upload interface
