# UCH Prop Library

BepInEx 5 library for Ultimate Chicken Horse mods that add new props. It adds nothing by itself.

A mod describes its prop, and the library puts it into the party box, the free-play inventory, the tablet,
rulesets, saved levels, Twitch voting and the network code.

    [BepInPlugin("me.uch.myprop", "My Prop", "1.0.0")]
    [BepInDependency(UCHPropLib.Plugin.Guid)]
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            PropLibrary.Register(new PropDefinition
            {
                Id = "me.myprop",                 // permanent: saved levels refer to it
                Name = "My Prop",
                Template = "Spikey Ball",         // vanilla prop to copy colliders and settings from
                Behaviour = typeof(MyProp),       // subclass of PropBlock
                Sprite = SpriteLoader.FromResource("myprop.png", 256f)
            });
        }
    }

`PropBlock` has helpers for finding living players and for sending messages to the other players' copies of
the prop. [Follow Mine](https://github.com/Tobias2888/UCH-FollowMine) is a complete example.

## Good to know

- Everyone in a lobby needs the same prop mods in the same versions. While a prop is registered, the library
  changes the matchmaking key, so you are only matched with players who have the same props.
- Levels and rulesets with modded props also load in the plain game; the modded props are just missing there.
- Rulesets that switch the template off also start with the new prop off.

## Install

Download the zip from the [latest release](https://github.com/Tobias2888/UCH-PropLib/releases/latest), then in
r2modman: Settings > Import local mod.

## Build

    dotnet build -c Release -t:Package

The zip ends up in `dist/`. The build needs the game and an r2modman profile with BepInEx. If they are not in the default places, pass
`-p:GameDir=...` and `-p:ProfileDir=...`, or set both in a `Directory.Build.props`.

## License

[MIT](LICENSE)
