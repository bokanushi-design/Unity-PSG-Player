# Unity PSG Player

[日本語](README_JP.md)

This library synthesizes PSG (Programmable Sound Generator) sound sources—commonly known as 8-bit sound—for retro game consoles like the NES within Unity.  
Performance data is specified using MML (Music Macro Language) text, allowing you to easily synthesis sound  in using only scripts by describing the music score with text.  
It is designed to achieve sound characteristics similar to the NES (and Game Boy) sound source.
Since the library does not contain any waveform files, you can reduce the size of the build.  
Also minimized CPU load as much as possible so that you can stream PSG while playing the game.  
Since it is a Unity C# script built entirely using standard classes, it is easy to customize.  
> The documents included in this library have been translated into English using [DeepL](https://www.deepl.com/). Although I have reviewed the content, there may be some incorrect translations. If you find anything that seems off, please let me know.  

## Why I made this

In Unity, whenever I wanted to play a sound effect when a button was pressed, I found it a hassle to create or search for a sound file that was just 0.1 seconds long.  
So, I thought it would be great if I could create sound effects and background music using only scripts, and that's why I started working on it.

## What This Library Can Do

* 4 types of square waves, a triangle wave, 4 types of noise, wave table, and DPCM can be synthesized. The triangle wave is a 4-bit waveform.
* Performance expressions include sweep, LFO (vibrato), and volume envelope.

>I'm not aiming for a perfect recreation of the NES sound source. (It's too much trouble.)  I'm developing this solely to play sounds within Unity, without creating or searching for sound clips.  

For details, refer to the [Manual](./Unity%20PSG%20Player%20-%20manual_EN.md), [Script reference](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md) and [MML reference](./Unity%20PSG%20Player%20-%20MML%20reference_EN.md).

## Intended Use

* For retro-style game BGM and sound effects.
* When it's a hassle to create or search for sound effects one by one.
* For middle-aged guys like me who want to feel a little nostalgic...

## System Requirements

* Unity 2022.3 (LTS) or later

> I suspect it will work on versions prior to the above, but this has not been confirmed.

## Supported Platforms

* Operation verified
  * Windows
  * Android
* Partially supported
  * Web GL (Streaming is not supported)
* Unverified
  * Other than the above

> Since browsers do not support dynamic streaming, WebGL only supports rendering.  
> For other platforms, since I don't have the means to verify them myself, I'd appreciate it if you could report them to me.

## Quick Guide

* Download the unitypackage from the [Releases](https://github.com/bokanushi-design/Unity-PSG-Player/releases) page and import it into your project.
* Also available on the [Unity Asset Store](https://assetstore.unity.com/packages/tools/audio/psg-player-417628).

### Basic Usage

1. Place the PSG Player prefab in the hierarchy.  
![fig01](./img/fig01.png)

2. Prepare a PSGPlayer Class Instance in the script you are operating, and attach the PSG Player object you have placed.  
![fig02](./img/fig02.png)

3. The MML written in the [mmlString](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#mmlstring) variable of the PSGPlayer is played by [Play()](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#play).  
For details on MML, refer to the [MML Reference](./Unity%20PSG%20Player%20-%20MML%20reference_EN.md).  
![fig03](./img/fig03.png)

### Multi-channel Usage

1. Place the PSG Player prefab according to the required number of channels.  
![fig04](./img/fig04.png)

2. Attach the MultiChannelController script to an appropriate game object.  
3. Assign the placed PSG Player to the [psgPlayers](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#psgplayers) field in the MultiChannelController from the Inspector.  
![fig05](./img/fig05.png)

4. Place the MML into the [multiChMMLString](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#multichmmlstring) variable of MultiChannelController, then use [SplitMML()](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#splitmml) to distribute the MML to each channel, and then play it using [PlayAllChannels()](./Unity%20PSG%20Player%20-%20Script%20refernce_EN.md#playallchannels).  
![fig06](./img/fig06.png)

## Planned update (maybe)

* MML Extension for Visual Studio Code

> Since building an MML editor in Unity is difficult, I plan to make it possible to build one in Visual Studio Code.  
> If possible, I'd also like to set up a system that allows PSG sounds to be played directly from VSC.  

## Change log

* `v1.0.0`
  * Now that all the features I wanted to include are in place, I’m releasing this as the official version.
  * Support for comments in the MultiChannelController's SplitMML() method
  * Fixed a WebGL issue in the sample scenes
* `v0.9.12 beta`
  * Supports loop playback starting from the loop point of a rendered AudioClip
  * Support for in-class playback of AudioClips mixed using MultiChannelController
  * WebGL Support for Each Sample Scenes
* `v0.9.11 beta`
  * Supports Game Boy noise sounds
  * Revised some constants
  * Move the tool-related files from the “Samples” folder to the “Tools” folder
* `v0.9.10 beta`
  * Supports wavetable synthesize
  * Fixed an issue with playback in WebGL
  * Fixed a bug that prevented the build due to AudioClipToDPCM
* `v0.9.9 beta`
  * Supports DPCM
* `v0.9.8 beta`
  * The class name no longer matched its functionality, so MMLSplitter has been renamed to MultiChannelController.
  * Added ChannelSyncMaaker
* `v0.9.7 beta`
  * Added NoteSyncMute
* `v0.9.6 beta`
  * Supports asynchronous rendering
* `v0.9.5 beta`
  * Supports frequency-specific tones
* `v0.9.4 beta`
  * Added rendering functionality
  * Nested Repeats Supported
* `v0.9.3 beta`
  * Supports exporting and importing sequence data in JSON format
* `v0.9.2 beta`
  * Modify the high-frequency behavior of the triangle wave
* `v0.9.1 beta`
  * Change the access modifier of the tickPerNote variable in PSG Player class to public
* `v0.9 beta`
  * A version I expect to work for now.  

## References

NESSOUND.TXT <https://www.nesdev.org/NESSOUND.txt>  
<https://www.chciken.com/tlmboy/2025/03/24/gameboy-apu-noise.html>  
<https://dic.nicovideo.jp/a/fc%E9%9F%B3%E6%BA%90>  
<https://dic.nicovideo.jp/a/gb%E9%9F%B3%E6%BA%90>

## License

* This library is under the MIT License.
