# PokeBuild (name not final)
A work in progress tool to build Gen V romhacks from assorted files, in a way that saves you from having all your progress saved in the ROM itself.

To run: `./PokeBuild.exe path/to/pokebuild.toml`

A sample `pokebuild.toml` file is located in the `Samples/` folder.

### Wishlist:
Some thoughts on where I'd like to take this project, none of these are guaranteed to happen.
- Fix exporting directly to .nds files
- Allow for "manual" tasks, where the program waits for user input to continue and the user can mess with the files
- Support for adding code patches, particularly the one to expand the area data limit
- Integration with other tools as needed
- Ability to split the toml into multiple files, could become unwieldy otherwise