# ME HKX Converter

Requires net9.0-windows
Current releases are in x86

This project is a CLI tool to convert souls games character animation files in
HKX format to XML or JSON. It basically dumps all the information of the 
original HKX to a readable semistructured file, for whatever that may be useful
for you. It also converts the skeleton.hkx to XML or JSON. 

It is an extension of the awesome project DSAnimStudio from Meowmaritus, which
had all the HXK format figured out, so I used its source code to implement a 
command line interface to process in batch some models and animations.

The need was to dump these animation files to convert them later to Unity 
animations, which is also done and you can find the tool in this repo. 
The converter has been tested with animations from DS1, DS2, DS3 and ER. It 
theory, it should work with the rest of the souls games, but I haven't tested.
Each game had specific parameters and needs required by the DSAnimStudio parser,
so I basically extern those parameters into the CLI. 

The animation HKX files where extracted using UXM.Selective.Unpack.2.4.2.0 and
WitchyBND-3862-v2-15-1-1-1753475129. Future versions should work too, but I rather 
give you my complete scenario. You can find many tutorial videos about exporting 
files from the games. The animations are in files with anibnd in the name. 

You can either download the code and compile it or get the executable file in 
the releases section. The releases come with some handy BAT files for execution.

This project is made purely for fun, with no commercial intentions and no 
intention of disrespecting the original authors of the content. It should be 
used accordingly.

-Full programmer disclosure: About 10 years ago I did a similar converter just 
for DS1, all by myself and it took me such a long time... It worked fine just 
for that game and I didn’t want to do it for the rest of the games because it 
was just too much. Until now, because the unpacking of the games is very mature
and there are tools for almost every part of the process of extracting models 
from most of the titles. But the main reason was that AI is available so I took 
one of them and guided it to build this functional CLI. So the merit of the 
development is not mine, first because I use external classes that are the ones 
that do the real hard job of the parsing; and second because I didn’t write the 
code, or almost none. Anyway, I hope that doesn’t offend any colleague out there 
or the authors of DSAnimStudio. Praise the sun-

