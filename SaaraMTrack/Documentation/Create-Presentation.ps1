$ErrorActionPreference = 'Stop'

$path = Join-Path $PSScriptRoot 'SaaraMTrack_Presentation.pptx'
$ppt = New-Object -ComObject PowerPoint.Application
$ppt.Visible = -1
$presentation = $ppt.Presentations.Add()

function Add-BulletSlide($title, $bullets) {
    $slide = $presentation.Slides.Add($presentation.Slides.Count + 1, 2)
    $slide.Shapes.Title.TextFrame.TextRange.Text = $title
    $slide.Shapes.Item(2).TextFrame.TextRange.Text = ($bullets -join "`r`n")
}

function Add-TextSlide($title, $text) {
    $slide = $presentation.Slides.Add($presentation.Slides.Count + 1, 2)
    $slide.Shapes.Title.TextFrame.TextRange.Text = $title
    $slide.Shapes.Item(2).TextFrame.TextRange.Text = $text
}

Add-BulletSlide 'Saara mTrack – Lead & Transaction Management System' @('Your Name', 'Internship + Company')
Add-TextSlide 'Introduction' 'Saara mTrack is a web-based Lead and Transaction Management System developed during internship. The platform integrates the full flow from Lead to Activity to Transaction with better validation, role-based access, and reporting support.'
Add-BulletSlide 'Problem Statement' @('Disconnected modules (Lead, Activity, Transaction)', 'Poor data consistency', 'Weak validation', 'Limited reporting')
Add-BulletSlide 'Objective' @('Integrate Lead ? Activity ? Transaction', 'Improve data validation', 'Role-based access', 'Better reporting & dashboard')
Add-BulletSlide 'Tech Stack' @('ASP.NET MVC (.NET Framework)', 'SQL Server + ADO.NET', 'Bootstrap + JavaScript')
Add-BulletSlide 'System Workflow' @('Lead ? Activity ? Transaction ? Dashboard/Reports')
Add-BulletSlide 'Features Implemented' @('Lead validation improvements', 'Activity image upload', 'Transaction & billing system', 'Excel report export', 'Role-based access control', 'Dashboard with KPI')
Add-BulletSlide 'Work Done So Far' @('Core modules completed', 'Workflow integrated', 'Dashboard & reports done', 'Testing ongoing')
Add-BulletSlide 'Future Work' @('AI suggestion feature', 'Testing phase', 'Mobile responsiveness', 'Code optimization')

$savedPath = $path
try {
    $presentation.SaveAs($savedPath)
}
catch {
    $savedPath = Join-Path $PSScriptRoot ("SaaraMTrack_Presentation_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".pptx")
    $presentation.SaveAs($savedPath)
}
$presentation.Close()
$ppt.Quit()

Write-Host "Created: $savedPath"
