# UCH Prop Library

BepInEx 5 library for Ultimate Chicken Horse mods that add new props. It adds nothing by itself.

A mod describes its prop, and the library puts it into the party box, the free-play inventory, the tablet,
rulesets, saved levels, Twitch voting and the network code. Every new prop starts as an exact copy of a vanilla
prop, its *template*. You decide how much of that copy you change.

## Three kinds of props

**An exact clone**, behaviour included. Change its settings in `Configure`:

```csharp
[BepInPlugin("me.uch.myprops", "My Props", "1.0.0")]
[BepInDependency(UCHPropLib.Plugin.Guid)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        PropLibrary.Register(new PropDefinition
        {
            Id = "me.bigspring",            // permanent: saved levels refer to it
            Name = "Big Spring",
            Template = "Spring",            // the vanilla prop to copy
            Configure = prop => prop.transform.localScale = Vector3.one * 1.5f
        });
    }
}
```

**A clone with changes**: derive from the template's class and override what you need.

```csharp
PropLibrary.Register(new PropDefinition { Id = "me.fastsaw", Template = "Linear Saw", Behaviour = typeof(FastSaw) });

public class FastSaw : LinearSaw
{
    protected override void Act(float deltaTime) => base.Act(deltaTime * 2f);
}
```

**Your own logic**: derive from `PropBlock`. The template only supplies colliders, size and placement rules.

```csharp
PropLibrary.Register(new PropDefinition
{
    Id = "me.kicker",
    Template = "Spikey Ball",
    Behaviour = typeof(Kicker),
    Sprite = SpriteLoader.FromResource("kicker.png", 64f)   // embedded PNG, 64 pixels per grid square
});

public class Kicker : PropBlock
{
    private float wait;

    public override void Reset()                            // before and after every run
    {
        base.Reset();
        wait = 0f;
    }

    protected override void Act(float deltaTime)            // every physics step of a run
    {
        wait -= deltaTime;
        Character near = PropTools.Nearest(transform.position, 2f);
        if (wait > 0f || near == null || !near.hasAuthority)
            return;
        wait = 1f;
        PropTools.Push(near, Vector2.up * 25f);
        Send(1);                                            // tell everyone, this player included
    }

    protected override void OnMessage(byte kind, int value, Vector2 position) => this.PlaySound("SFX_Pieces_Spring");
}
```

Props made of several parts (barbed wire, ice, honey, treadmill, ferris wheel, DancingMover) can be cloned and
changed, but not used as template for a `PropBlock`.

[Follow Mine](https://github.com/Tobias2888/UCH-FollowMine) is a complete example of the third kind.

## What else is there

| For | Use |
|---|---|
| finding, killing, pushing players; sounds; camera shake | `PropTools` |
| shots, effects and other objects that belong to a run | `prop.Spawn(...)`, removed when the run ends |
| telling the other players' games something | `prop.Send(...)`, received by `PropBlock.OnMessage` or `IPropReceiver` |
| settings per placed prop, saved with the level | `IPropData` |
| animated artwork | `SpriteLoader.SheetFromResource` and `SpriteAnimation` |
| settings that must be the same for all players | `PropDefinition.LobbyKey` |
| recognising a mod prop | `ModProp.Of(placeable)`, `PropTools.FindPlaced(id)` |

Every player's game simulates props itself. Let one game decide what must be the same for everyone (the host's, or
that of the affected player) and send the result.

## Template names

<details><summary>All 104 vanilla props, by class</summary>

- `AnimalCannon`: Cannon
- `AutoDoor`: Automatic Door, One Way Door
- `Beehive`: Beehive
- `Blackhole`: Blackhole
- `Bomb`: 3x3 Bomb, Bomb Mini, Bomb Mega
- `Coin`: Coin
- `CollapsingBlock`: Trap Door
- `CrumblingBlock`: CrumbleBlockA, CrumbleBlockB, CrumbleBlockC, CrumbleBlockD, CrumbleBlockE, CrumbleBlockF, CrumbleBlockG, CrumbleBlockH, CrumbleBlockI, CrumbleBlockJ, CrumbleBlockK, CrumbleBlockL, CrumbleBlockM, CrumbleBlockN, CrumbleBlockO, CrumbleBlockP, CrumbleBlockQ, CrumbleBlockR, CrumbleBlockS
- `DancingMovingMultipiecePlatform`: DancingMover
- `FerrisWheel`: FerrisWheel
- `FireHydrant`: Fire Hydrant
- `FlippingBlock`: Flipping Spikes
- `GoalBlock`: Goal Block
- `HockeyShooter`: HockeyShooter
- `HorizontalMovingPlatform`: Horizontal Moving Platform, Horizontal Moving Platform Setpiece, LongDistanceMove, DiagonalMover, LongDistanceMove SetPiece, DiagonalMover Setpiece
- `Jetpack`: Jetpack
- `JetpackDispenser`: Jetpack Dispenser
- `Lighter`: Flamethrower
- `LinearSaw`: Linear Saw
- `MovingPlatform`: Floating Platform
- `MultipieceBlock`: Barbed Wire x1, Barbed Wire x2, Barbed Wire x3, Honey, Ice, Double Ice, Triple Ice, Honey Set Piece, Barbed Wire x3 Setpiece
- `Placeable`: Block, Double Block, Triple Block, 4-Block, 5-Block, 6-Block, Barrel, Hay Bale, L-Girder, Stairs, Spikey Ball, Start Plank, SetPiece00, SetPiece101, SetPiece102, SetPiece103, SetPiece104, SetPiece105, SetPiece106, SetPiece107, SetPiece108, SetPiece109, SetPiece110, SetPieceScaffold, Scaffold, SetPiece_InvisibleWall, SetPiece_DeathPit
- `PressureTriggerSpikes`: PressureTriggerSpikes
- `ProjectileLauncher`: Crossbow, Ball Launcher, PaperAirplaneShooter
- `PunchingBlock`: PunchingBlock
- `PunchingPlant`: PunchingPlant
- `RotateBlock`: Spinning Tire, Spinning Death, Spinning Tire Set Piece, SmoothRotate, SmoothRotate SetPiece
- `Spraypaint`: Spraypaint, Small Spraypaint, Large Spraypaint
- `Spring`: Spring
- `Stopwatch`: Stopwatch
- `SwingingAxe`: SwingingAxe
- `Teleporter`: Teleporter
- `Thwomp`: Thwomp
- `Treadmill`: Treadmill, TreadmillSetpiece
- `UpBlower`: UpBlower
</details>

## Good to know

- Everyone in a lobby needs the same prop mods in the same versions, and the same version of this library. While a
  prop is registered, the library changes the matchmaking key, so you are only matched with players who have the same.
- Levels and rulesets with modded props also load in the plain game; the modded props are just missing there.
- Rulesets that switch the template off also start with the new prop off.
- It runs alongside [CustomBlocks](https://github.com/batram/UCH-CustomBlocks) in local games. Online, some of the
  blocks of CustomBlocks itself look different to other players. A `PropBlock` that is placed on one of its background
  layers is only decoration and doesn't act (`ModProp.IsDecoration`).
- If a prop can't be added, the reason is in BepInEx's log.

## Install

Download the zip from the [latest release](https://github.com/Tobias2888/UCH-PropLib/releases/latest), then in
r2modman: Settings > Import local mod.

## Build

    dotnet build -c Release -t:Package

The zip ends up in `dist/`. The build needs the game and an r2modman profile with BepInEx. If they are not in the default places, pass
`-p:GameDir=...` and `-p:ProfileDir=...`, or set both in a `Directory.Build.props`.

## License

[MIT](LICENSE)
