# SnS Quick Guard (SnsQuickGuard) 1.1.2

With Sword & Shield, pressing guard in the middle of an attack, a roll, a landing and similar actions starts a guard at once, and letting go skips the shield-lowering motion so you can move right away. With `ReleaseWaitGuardStart` set to `false`, the guard start motion is also cut the moment you let go.

## What it does

- With Sword & Shield, pressing guard during an attack, a roll, a landing, or while being pushed back by a guarded hit starts a guard at once.
- Letting go of guard skips the shield-lowering motion (about 0.27 s), so you can move right away.
- Quicker release (`ReleaseWaitGuardStart` set to `false`): after a short tap, the guard start motion (about 0.6 s) is not played to its end; the guard drops the moment you let go and you can move at once. A short tap then also guards for a shorter time. This is off by default (`ReleaseWaitGuardStart` defaults to `true`).
- The mod uses the normal guard start action, so effects that happen at guard start, such as the Offensive Guard skill, work as usual.
- It works only for your own hunter while Sword & Shield is equipped. By default only ground actions can be cancelled into guard; aerial actions, wall run, drawn-weapon slinger actions, flinches and knockdowns cannot.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\SnsQuickGuard\SnsQuickGuard.dll` exists.
3. The config file `nativePC\plugins\CSharp\SnsQuickGuard\SnsQuickGuard.json` is created on the first start. Edit it while the game is closed.

## Usage

Guard as usual with Sword & Shield. There is no on/off key; to turn the mod off, set `Enabled` to `false`.

- Default inputs: controller `R2` (`GuardButtons`) and the mouse forward button `XButton2` (`GuardMouseButtons`). The keyboard setting `GuardKeys` defaults to `[]`.
- `XButton2` is the author's own binding. The mod cannot read your in-game key binding and treats only the inputs listed in these three settings as guard. Set them to the inputs you use for guard in the game first, and set the ones you do not use to `[]`. If you list a button that is not your guard, pressing it during an attack or another cancellable action also starts a guard.
- Write controller buttons with PlayStation names such as `R2` or `L1`, keyboard keys with key names such as `LeftShift`, and mouse buttons as `Left`, `Right`, `Middle`, `XButton1` (back) or `XButton2` (forward).
- `F5` opens the settings menu: switch the mod and the quicker release (`ReleaseWaitGuardStart` set to `false`) on or off during play, with immediate effect.

## Settings

Action numbers are written as `"set:id"` (for example `"3:75"`) or as a range `"set:first-last"` (for example `"3:18-22"`, lower number first, at most 4000 apart); set 3 is the Sword & Shield action list. Entries that cannot be read are ignored with a warning in the SharpPluginLoader log.

| Setting | Default | Description |
|---|---|---|
| `Name` | `"SnsQuickGuard"` | Config name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false` turns the mod off. |
| `GuardButtons` | `["R2"]` | Controller buttons that count as guard (PlayStation names: `R2`, `R1`, `L1`, ...). |
| `GuardKeys` | `[]` | Keyboard keys that count as guard (`LeftShift`, `LeftControl`, ...). `[]` means none. |
| `GuardMouseButtons` | `["XButton2"]` | Mouse buttons that count as guard: `Left`, `Right`, `Middle`, `XButton1` (back), `XButton2` (forward). `[]` means none. |
| `GuardAction` | `"auto"` | The guard start action. `"auto"` finds it by name (it is `3:75`); you can also write it directly, e.g. `"3:75"`. Must be `set:id` with set 0-3; otherwise `"auto"` is used. |
| `CancelActions` | `["3:5", "3:7", "3:12", "3:18-22", "3:25-28", "3:34-40", "3:70-74", "3:77", "3:79-91", "3:94-95", "3:98", "3:102", "3:107", "3:110", "3:124-128", "3:133-134"]` | Actions that can be cancelled into guard. The default holds ground actions only: drawing the weapon, rolls, landings, bouncing off a hard part, being pushed back while guarding, ground attacks, slow walk and the shield-lowering motion. |
| `DefaultsVersion` | `6` | Version of the `CancelActions` defaults, written by the mod. Do not change: a value lower than `6` makes the mod replace `CancelActions` with the defaults on start. |
| `ReleaseToIdle` | `true` | When every guard input is let go during one of `ReleaseFrom`, go straight to `ReleaseAction` and skip the shield-lowering motion. `false` gives the normal shield-lowering motion. |
| `ReleaseFrom` | `["3:75-78"]` | Actions during which letting go returns you to idle: guard start, guard, guard end, guard walk. |
| `ReleaseAction` | `"3:0"` | The action started when you let go. `3:0` is the idle stance. Must be `set:id` with set 0-3; otherwise the return to idle is switched off with a warning. |
| `ReleaseWaitGuardStart` | `true` | `true`: after a short tap, the guard start motion plays to its end as in the unmodded game, and only the shield-lowering motion is skipped. `false`: quicker release, the guard start motion is also cut the moment you let go. |
| `ReleaseRetryFrames` | `4` | How many more frames the mod repeats the return to idle when it did not take effect. 0-600; `0` means no retry (negative values count as 0). |
| `ReleaseAfter` | `["3:35-40"]` | If you let go of guard during one of these actions, the action plays to its end and the shield-lowering motion after it is then skipped. Default: being pushed back by a guarded hit. `[]` leaves this case to the game, so the shield-lowering motion plays. |
| `CancelFromSlinger` | `false` | `true` also lets drawn-weapon slinger aiming and shots (not aiming in the air) be cancelled into guard. A guard press during a burst shot then also cuts the burst shot and its follow-up. |
| `CancelAfterBurstShot` | `false` | `true` lets guard cancel a burst shot once `BurstShotGuardDelay` seconds have passed since it started, and the jump attack that follows it. Cancelling the burst shot means the jump attack does not come out. |
| `BurstShotGuardDelay` | `0.3` | Seconds (real time, not game frames) from the start of the burst shot before `CancelAfterBurstShot` lets guard cancel it. Negative values count as 0. Used only when `CancelAfterBurstShot` is `true`. |
| `LogActions` | `false` | `true` writes every Sword & Shield action (number and name) and every guard and release the mod does to `SharpPluginLoader.log`. Useful for finding action numbers. |

## Settings menu (F5)

- Press `F5` in the game to open the settings menu. It is built into this mod, so there is nothing else to download.
- The menu lists all SharpPluginLoader mods you have installed. Most mods by LoneWolfYamamoto can be switched on and off and set up there while you play.
- With several of these mods installed, there is still only one menu.
- The menu starts in English and can be switched to Japanese. The language also applies to the settings screens of the mods. Its key (`MenuKey`), its language and the values you change are kept in `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json`. Mods with a settings screen of their own keep their settings in their own json file.
- A value you changed in the menu is used again at the next start, even if you edit the mod's config file. To change it, use the menu again, or delete `ModMenuSettings.json` while the game is closed.

## Multiplayer

- The mod works in multiplayer. It allows cancels the unmodded game does not, so it gives you an advantage.
- It does not change other players' hunters and sends nothing over the network itself.

## Known issues

- About one frame of the shield-lowering motion can still show.
- `CancelAfterBurstShot` does not tell a burst shot from a normal drawn-weapon slinger shot. With the vanilla Sword & Shield moveset, a normal shot may also be cut by guard after the delay.
- The default `BurstShotGuardDelay` of `0.3` seconds is an estimate. If a guard press stops the shot itself, raise it.

## Works well with

- SnsClawInstant (pressing the clutch claw during a dodge starts the Clutch Claw Uppercut at once): during a dodge you can start either a guard or the uppercut at once. If you press both buttons at almost the same time, the later press wins.
- The author's other Sword & Shield mods also work together with this one, and their default keys do not overlap: SnsBurstFirst (the slinger starts in Slinger Burst mode when you draw), SnsNoMount (your attacks no longer build up mount), SnsLongReach (attack hitboxes reach further).

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\SnsQuickGuard`. When you have removed all mods by LoneWolfYamamoto, you can delete the folder `ModMenuSettings` too.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2) by Jipus: the Sword & Shield moveset mod used during development. No file of it is included, and it is not required.

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `SnsQuickGuard.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\SnsQuickGuard.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/SnsQuickGuard

## 日本語

**片手剣 攻撃中でもすぐガード**

片手剣で攻撃・回避・着地などの最中にガードを押すと、すぐにガードへ移ります。離すと盾を下ろすモーションを飛ばしてすぐ動けます。機敏化の設定（ReleaseWaitGuardStart を false）では、ガードの出始めも離した瞬間に切れます。

### 概要

- 片手剣で攻撃・回避・着地や、ガードで押し戻されている最中などにガードを押すと、すぐにガードを始めます。
- ガードを離すと、盾を下ろすモーション（約 0.27 秒）を飛ばして、すぐに動けます。
- 機敏化（`ReleaseWaitGuardStart` を `false`）：軽く押してすぐ離したときも、ガード開始のモーション（約 0.6 秒）を最後まで待たず、離した瞬間に構えを解いてすぐ動けます。そのぶん、軽く押したときにガードしている時間も短くなります。初期設定では機敏化はオフです（`ReleaseWaitGuardStart` の初期値は `true`）。
- 通常のガード開始を使うので、攻めの守勢などガード開始時の効果も普通に働きます。
- 自分のハンターが片手剣を持っているときだけ動きます。初期設定でガードに移れるのは地上の動きだけで、空中、壁走り、抜刀中のスリンガー、ひるみ・ダウンなどからは移れません。

### 使い方

片手剣でいつもどおりガードを押すだけです。オン/オフのキーはなく、止めるときは `Enabled` を `false` にします。

- 初期キーはパッドの `R2`（`GuardButtons`）とマウスの進むボタン `XButton2`（`GuardMouseButtons`）です。キーボードの `GuardKeys` は初期値 `[]` です。
- `XButton2` は作者の割り当てです。MOD はゲームのキー割り当てを読めず、ここに書いた入力だけをガードとして扱うので、最初にこの 3 つをゲームのガードの入力に合わせ、使わないものは `[]` にしてください。ガード以外のボタンを書くと、攻撃中などにそのボタンでもガードが出ます。
- パッドは `R2`・`L1` などの PlayStation の表記、キーボードは `LeftShift` などのキー名、マウスは `Left`・`Right`・`Middle`・`XButton1`・`XButton2` で書きます。
- `F5` の設定メニュー：ゲームの途中で、この MOD のオン/オフと機敏化（`ReleaseWaitGuardStart` を `false`）を切り替えられ、すぐ効きます。

### 主な設定

- `ReleaseToIdle`（初期値 `true`）：`false` にすると、ガードを離したときに盾を下ろすモーションが普通に出ます。
- `ReleaseWaitGuardStart`（初期値 `true`）：軽く押してすぐ離したときは、MOD なしと同じくガード開始のモーション（約 0.6 秒）を最後まで出してから、盾を下ろすモーションを飛ばします。`false` にすると機敏化になり、ガード開始もすぐに切ります。
- `ReleaseAfter`（初期値 `["3:35-40"]`）：ガードで押し戻されている最中に離したときは、押し戻しを最後まで出してから盾を下ろすモーションを飛ばします。`[]` にすると、この場合は盾を下ろすモーションが普通に出ます。
- `CancelFromSlinger`（初期値 `false`）：`true` で、抜刀中のスリンガーの狙い・発射からもガードに移れます。強化撃ちの最中に押すと、強化撃ちとそのあとの動きも切れます。
- `CancelAfterBurstShot`（初期値 `false`）：`true` で、強化撃ちの開始から `BurstShotGuardDelay` 秒（初期値 `0.3`）たったあとと、続くジャンプ攻撃の最中にガードに移れます。強化撃ちを切ると、ジャンプ攻撃は出ません。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動きます。MOD なしではできないキャンセルができるので、有利になります。
- ほかのプレイヤーのハンターは変えず、MOD が自分で通信して何かを送ることもありません。

### 注意点

- 盾を下ろすモーションが 1 フレームほど見えることがあります。
- `CancelAfterBurstShot` は強化撃ちと通常のスリンガー発射を区別しません。元のゲームの片手剣のモーションでは、通常の発射も待ち時間のあとにガードで切れることがあります。
- `BurstShotGuardDelay` の初期値 0.3 秒は目安です。ガードを押すと発射そのものが止まるときは、値を大きくしてください。

### おすすめの組み合わせ

- SnsClawInstant（回避からクラッチクローの昇竜をすぐ出す）：回避中に、ガードと昇竜のどちらもすぐ出せます。2 つのボタンをほぼ同時に押すと、後に押したほうが優先されます。
- 同じ作者のほかの片手剣の MOD（SnsBurstFirst、SnsNoMount、SnsLongReach）とも一緒に使えます。初期キーも重なりません。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2)（Jipus）：開発に使った片手剣のモーション MOD です。同梱しておらず、必須ではありません。

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\SnsQuickGuard\SnsQuickGuard.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\SnsQuickGuard\SnsQuickGuard.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 設定メニュー（F5）

- ゲーム中に `F5` を押すと、設定メニューが開きます。この MOD に入っているので、ほかに導入するものはありません。
- メニューには、導入している SharpPluginLoader の MOD がすべて並びます。LoneWolfYamamoto の MOD は、ほとんどがゲーム中にオン/オフと設定を変えられます。
- この作者の MOD を複数入れていても、メニューは 1 つだけです。
- 初めは英語で、画面の上で日本語に切り替えられます。各 MOD の設定画面も同じ言語になります。メニューのキー（`MenuKey`）、言語、変えた値は `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json` に残ります。自分の設定画面を持つ MOD の設定は、その MOD の json に残ります。
- メニューで変えた値は、MOD の設定ファイルを書き換えても、次の起動でまた使われます。変えるときはメニューで変え直すか、ゲームを閉じて `ModMenuSettings.json` を削除してください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\SnsQuickGuard` フォルダを削除します。
- この作者の MOD をすべて削除したら、`ModMenuSettings` フォルダも削除できます。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/SnsQuickGuard
