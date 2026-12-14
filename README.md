
# Photo Rebel - PhotoPostPro 

Photo Rebel is a **complete** software solution for the Digital Photography enthousiast, amateur or pro, beginner or experimented.

- Non-Destructive Edits
- Complete 'Raw' Support
- MTP Camera Connexion
- Floating Point Editing and Image Processing
- Extensive Image Library Management
- 'Pro' Exports: file formats, borders, watermarks, signatures
- Photo Book Designer and PDF Generator

<p align="left"><img src="..\Screenshots\Screenshot_Library_JP - Small.png" height="500"/>

Photo Rebel will: 

- **Connect** to your camera (1) or iPhone (2) and download the images you pick to your Personal Computer.

- **Organize** and classifly the images (3) on your PC storage system, analysing EXIF metadata, building a well and clearly structured photo library.

- **Import** any images (3) from any storage device, like a secondary disk or zip drive you might have, into your library. 

- Help you **browse** your library and easily find the images you want.

- Assist you with the somewhat 'painful' and time consumming process of **culling and rating** your pictures.

- Help you **edit your photos** providing advanced tools and a solid workflow designed with the help of professional photograpphers.

- **Export** your photos in the best usage size and format, for print, web publishing or gallery. (4) 

- Help you **sign and watermark** your photos: Customize borders, signature text, fonts, style, placement, colours.

- Photos have been shot to be seen: The **gallery** will showcase them: Full screen slide-Show, Set images as Desktop Background.

- Photo Rebel builds **photobooks** from your library, or any other images.

- Photo Rebel **speaks your language**: Localized by fluent and native (human) speakers to: French, Italian, Japanese, Spanish (partially - still in progress), English. 10+ other languages machine translated (5) (7)

- Photo Rebel truly hates the cloud and does not require the Internet: Preserve your privacy, keep your photo safe from AI 'harvesting'. 

- Photo Rebel uses no GPU support, no AI and works perfectly on 'old' computers.

# Screenshots 

The main screen of the library: 

<p align="left"><img src="..\Screenshots\Screenshot_Library_JP - Small.png" height="500"/>

Importing images into your library: 

<p align="left"><img src="..\Screenshots\Screenshot_Import_EN - Small.png" height="500"/>

Editing Tools - Composition: 

<p align="left"><img src="..\Screenshots\Screenshot_Composition_IT - Small.png" height="500"/>

Editing Tools - Color Grading with *.cube LUT's: 

<p align="left"><img src="..\Screenshots\Screenshot_Grading_FR - Small.png" height="500"/>

Export Tool: 

<p align="left"><img src="..\Screenshots\Screenshot_Export_EN - Small.png" height="500"/>

Gallery 

<p align="left"><img src="..\Screenshots\Screenshot_Gallery_ZH - Small.png" height="500"/>

# Editing Tools ~ Your workflow 

- Mirroring 

- Portrait vs Landscape Adjustment 

- Straightening (6)

- Cropping 

- ISO Grain Denoise - for low light scenes. 

- Global Exposure: Combined Gamma, Multiply, Shift

- Recovery: Highlights and Shadows

- Selective exposure corrections, gradients and spotlight. 

- White Balance: Three algorithms available: Direct, Gray World, White Patch 

- Contrast: Contrast, Blur, Brightness mix

- Color grading with *.cube or *.3DL LUT's - The "Lut Explorer" will help you choose the best LUT...

- Manual Color grading : Global saturation or per channel vibrance  

- Sharpening 

- Misc. Filters: Grayscale, Sepia, Hue Rotation, Vignette, Polaroid, Kodachrome, etc...

You can skip any step and go back and forth editing steps as you wish. (8)


# Install ~ FOR NOW 

For Now: Windows Only - x64 Only  
	(No support for 32 bit platforms, ARM processors, macOS, Unix'es) 

There is NO installation program. (yet)

- Download Zip file. (9) 

- Extract to some folder.

- Keep all content together, do not move files around, do not rename files.

- Optionally: Create a shortcut, pin to taskbar... 

- Ready: Click the colorful icon to launch Photo Rebel. 


# Uninstall ~ FOR NOW 

There is NO uninstallation program. (yet)

- Delete Program: Delete the folder you extracted. This will ONLY delete the program.

- Delete Program Data: Navigate to "Documents". Open "Lyt" subfolder, Open "PhotoRebel" subfolder, delete everything. This deletes applications settings and preferences.

- Delete Imported images: Navigate to "Pictures". Open "PhotoRebel" subfolder, check what you want to keep, delete what you want to delete.

# Updates ~ FOR NOW 

There are NO automatic updates. (yet)

Manual Code Update: 

- Perform the "Delete Program" step above. STOP there. KEEP program data, KEEP images.

- Back to Install steps: Re-install the program as shown in the "Install" section above

# Minimum Computer Configuration

**Will handle 20 Mega pixel images** 

- Intel 64 bit computer, quad-core, 3 GHz

- Windows 10 or 11 

- 8 GB Memory 

- No GPU requirements

- Solid State hard drive recommended by not necessary 

# "Flying" Computer Configuration 

**Will easily handle 60 Mega pixel images**

- Intel 64 bit computer, eight-core, 4 GHz

- Windows 11 

- 16 GB Memory 

- No GPU requirements

- Solid State hard drive 

# Dependencies 

Photo Rebel is built on top of: (9)

- Avalonia / Skia 
- LibRaw
- Media Devices 
- Image Sharp 
- Metadata Extractor 
- Openize 
- MVVM Community Toolkit 
- Microsoft Hosting Dependency Injection Framework  

# Notes

(1) Hundreds of camera models supported, old and new. Thanks to the MTP integration. 

(2) Apple will not let any program remove files, photos or images from your iPhone or iPad device: So... iPhones are Read-Only.

(3) All images formats are supported: HIEC (iPhone), RAW (via LibRaw) and all well-known classic desktop formats, such as JPG, WebP, PNG, etc. Exceptions: AVIF, JLX. 

(4) Supported exports image formats: JPG with configurable quality, WebP with configurable quality, PNG, BMP 

(5) Machine translated to: 
Bengali, Bulgarian, Chinese (Simplified), Chinese (Traditional), German, Greek, Hindi, Hungarian, Korean, Portuguese, Thai, Ukranian, Vietnamese. 

(6) Rotate by as little as 0.1 degrees - and of course way more, as needed.

(7) Help with translations is more than welcome and would be much appreciated.

(8) All editing steps calculations and processing are performed in Floating Point arithmetic to preserve high image quality.

(9) Photo Rebel is a 'modern' .Net 10 application. It is fully compiled to x86 native code (also known as 'AOT') and there is no need to download additional components or 'frameworks'. Everything is in the ZIP file.

# More Screenshots (for Black and White lovers)

Blend Luminance and Color images 

<p align="left"><img src="..\Screenshots\BW.jpg" height="500"/>

Use a specialized *.cube Lookup Table 

<p align="left"><img src="..\Screenshots\LutBW.jpg" height="500"/>
