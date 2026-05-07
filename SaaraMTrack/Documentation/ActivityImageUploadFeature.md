# Activity Image Upload Feature

## Overview
This feature allows users to upload multiple images when creating or editing activities. Images are displayed as thumbnails in the activity list and can be clicked to view full size.

## Changes Made

### 1. Database Changes
- **File**: `Database/AddImagesColumnToActivities.sql`
- Added `Images` column (NVARCHAR(MAX)) to the Activities table to store comma-separated image file names
- **Action Required**: Run this SQL script on your database before using the feature

### 2. Model Updates
- **File**: `Models/Activity.cs`
- Added `Images` property to store comma-separated image file paths
- Added `ImageFiles` property to handle file uploads from the form

### 3. Controller Updates
- **File**: `Controllers/ActivityController.cs`
- Updated `Create` action to handle multiple image uploads
- Updated `Edit` action to handle additional image uploads and preserve existing images
- Updated `Index` action to load images from database
- Images are saved to `~/Uploads/ActivityImages/` directory with unique GUID-based filenames
- Supported formats: JPG, PNG, GIF

### 4. View Updates

#### Create.cshtml
- Added file input field for multiple image uploads
- Form now uses `enctype="multipart/form-data"` to support file uploads
- Upload field appears after "Customer Notes" section

#### Edit.cshtml
- Added file input field for uploading additional images
- Displays existing images as 150x150px thumbnails
- Form now uses `enctype="multipart/form-data"` to support file uploads

#### Index.cshtml
- Added "Images" column to the activity table
- Displays image thumbnails (60x60px) for each activity
- Images are clickable and open in a new tab for full-size viewing

## Usage

### Creating a New Activity with Images
1. Navigate to Activities for a lead
2. Click "+ New Activity"
3. Fill in activity details
4. In the "Upload Images" field, click to select one or multiple images
5. Click "Save"

### Editing an Activity and Adding More Images
1. Navigate to Activities for a lead
2. Click the edit action for an activity
3. Existing images will be displayed in the "Existing Images" section
4. Use "Add More Images" field to upload additional images
5. Click "Update"

### Viewing Images
- In the Activities list, images appear as thumbnails in the "Images" column
- Click any thumbnail to view the full-size image in a new tab

## Technical Details

### File Storage
- Images are stored in: `~/Uploads/ActivityImages/`
- Filenames use GUID format to ensure uniqueness: `{guid}.{extension}`
- Multiple images are stored as comma-separated filenames in the database

### Image Formats Supported
- JPG/JPEG
- PNG
- GIF

### Security Considerations
- File uploads are only available to users with UserType 1 or 2 (not type 3)
- Images are validated by file extension through the HTML accept attribute
- Each file is saved with a unique GUID to prevent filename conflicts

## Notes
- The `~/Uploads/ActivityImages/` directory will be created automatically if it doesn't exist
- When editing, new images are appended to existing ones
- There is no built-in limit on the number of images per activity
- Consider adding file size validation or image count limits based on your requirements
