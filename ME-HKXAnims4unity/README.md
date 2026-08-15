# ME-HKXAnims4unity
ME-HKXAnims4unity is a Unity tool to convert animations from DS1, DS3 and ER in HKX json format exported with ME-HKXConverter. In theory, it can also be used for BB, Sk and DeS, but has not being tested with them.

## Requirements
-Unity 6
-Animations and skeleton files exported with ME.HkxConverter.Cli (which is part of this same repo).


## Installation
Download the source code or the latest release (the are both source code) and copy the .cs files into your Unity project.

## Usage
-For a complete guide, take a look at the Tutorials section of this repo-

### Convert the animations
	1.	Import into your Unity project the animations files exported by ME.HkxConverter.Cli in JSON format and the skeleton.
	2.	Create an instance of HKXAnims 4 Unity - Character animation pack (by right clicking on a folder). 
	3.	Add the skeleton of the character to the pack by dragging and dropping it into the inspector, having the pack selected.
	4.	Add each animation to the pack too.
	5.	Create an Animator (the normal Unity Mecanim animator)
	6.	Extend the animations pack file in the project explorer to reveal the animations.
	7.	Drop the animations into the animator and build it at your taste.

### Prepare a character
	1.	Drag the souls character into the scene.
	2.	To the character object add a HKX Avatar Rig component.
	3.	Extend the animations pack file in the project explorer to reveal the Avatar.
	4.	Assign the avatar to the HKX Avatar Rig component.
	5.	Assign the Animator created during the animations conversion phase to the character’s HKX Avatar animator controller.

Enjoy the magic.
