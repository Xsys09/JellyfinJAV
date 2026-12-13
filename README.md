# JellyfinJav
Don't expect perfection.

# Metadata Providers
* R18.dev (Videos)
* Javdatabase (Videos)
* AsianScreens (Actresses)
* Warashi Asian Pornstars (Actresses)

# Instructions
### Installation

This manifest targets Jellyfin 12.4 (the .NET 10 server) only. It will not load on Jellyfin 10.x.

Add the Repo url to Jellyfin using `https://raw.githubusercontent.com/Xsys09/JellyfinJAV/master/manifest.json`


### Usage
When adding the media library, make sure to select "Content type: movies".

### Example File Names
* abp200.mkv
* ABP200.mkv
* ABP-200.mkv
* some random text abp-200 more random text.mkv
> This should still be how it works, I didn't change any of the filename detection, I've only ever tested with ABP-200 type of file naming.

# Development
### Requirements
* Docker
* Docker Compose
* Python
* .NET 10.0 SDK
* Jellyfin 12.4

### Building
    $ ./build.sh
    # Visit localhost:8096

### Packaging
    $ python package.py
    # manifest.json will update, and the package will be zipped up in release/

### General
JAV files for testing purposes are stored in videos/

# Screenshots
![Grid Example](screenshots/example-grid.jpg)
![Video Example](screenshots/example-video.jpg)
![Actress Example](screenshots/example-actress.jpg)

# License
Licensed under AGPL-3.0-only
