MAPGrid

Developed by Micajah Capehart in 2024

Thank you for purchasing MAPGRID (beta)!

This is some simple documentation to get you started. Be sure to check the "Settings" asset located in the MAPGrid folder, 
it shows hotkeys for using the tool indide the scene view, some of which are in combination with the scroll wheel. And don't forget to look at the sample tileset.

You can create most MAPGrid assets by opening the Create menu in either the Project Window, or Hierarchy, 
to create Assets or a default tilemap respectively.

THE TILEMAP IN SCENE VIEW:
    To add a default tilemap: Right click in the Hierarchy, Go to MAPGrid > New Tilemap, and select it.
    In the Inspector, the fields in RED need to be assigned first. After setting all your settings, click Reinitialize Tilemap.

    Don't forget that you can open the MAPGrid scene overlay to edit without the Inspector.


TILESET PALETTE:
    -A tileset palette holds all your tilesets for a given tilemap.

     ⚠️ WARNING: NEVER remove a tileset from the palette after you have built a tilemap with it. 
     Doing so will likely result in the ABSOLUTE DESTRUCTION OF YOUR TILEMAP, AND I CANNOT HELP YOU WITH THAT!!

    -The Tileset Palette also contains an interaction matrix, which helps ensure that certain tilemaps never interact, similarly to the Physics Matrix in Unity.

TILESET:
    -This is essentially a group of Tiles. Here you can define your default tile config, rules, and whatnot.
    
    RULE CONFIGURATIONS:
        -This is where you define all your rules. Each "Rule Config" has a list of "Tile States" and "Relation Rules".
         When any individual Relation Rule succeeds, the list of Tile States is then iterated over, and the first one to pass it's condition check
         will be used. If no conditions are defined in a tile state, it automatically passes. If there is no "STOP" action in the tile state,
         the evaluation will continue on to the next Tile State. 
         
         Sound complicated? It is.

BRUSH PACK:
    -This is basically a Tileset Palette, but for Brushes.

    -Unlike the Tileset Palette, removing brushes from this will NOT break your tilemaps.

BRUSH:
    -This is used when placing tiles. Be sure to check the "Settings" asset located in the MAPGrid folder to see the Hotkey for opening the brush menu.

    -The brush uses a texture to define where to place tiles. The Opacity of each pixel determines the height of that tile, currently height stacks tiles instead of just raising them.



This tool is FAR from complete and still needs a LOT of work to become what I envision it to be.
However, I hope it will still be useful for your existing projects.
I will also try NOT to introduce any breaking changes in the future, but it's not impossible.

If you need any assistance, please reach out to us at team@mightyandpowerful.games