# Inventory V3 Changelog

## 3.1.0 — Flight, Saddlebags and QuestForge

The requirements are the same as 3.0.0, except that the QuestForge integration now needs **QuestForge 2.1** or newer. If you use both, update both from the Package Manager, in any order. Back up your project before updating.

### New

- **Mount saddlebags.** Animals can carry their own bag and wear their own gear. Their bag opens in the chest screen, packs worn by the animal add space, and animal gear can raise the animal's stats. Riders open their mount's bag by holding B. Whatever an animal carries is saved with the player. The demo now includes Bramble, a wolf with saddlebags.
- **Make an animal rideable (Horse AnimSet Pro).** Tick **Rideable** on the Helper's **Animal that carries things** card and it gets a seat fitted to its back, mount triggers, a riding camera point and controls for the rider. Beside an animal you can ride, Interact gets on; hold B (Select on a gamepad) opens its bags.
- **Set your player up to ride (Horse AnimSet Pro).** If your player can't ride yet, a second tick, **Set up … too**, gives them the riding animations, the rider component and the controls. It works with Inventory V3's Steve. Swords, axes and bows work from the saddle.
- **Ride through scene doors.** The animal you ride comes with you, with its health, bags and gear as they were, and stays where you leave it, also after saving and loading. Doors have an **Animals Come Through** option.
- **Can Fly and Grounded.** Can Fly unlocks Animal Controller's Fly state for a while. The timer only runs out while you're flying, more fuel (a Wind Gem, an updraft) adds time, a warning shows before it ends, and a flyer falls when it runs out. Grounded stops flight. Your characters keep their own Fly state unless you tick **Lock states effects grant** on their Malbers Status Target; then only Can Fly lets them fly (the demo's Steve works this way).
- **Five more movement effects:** Gliding, Spider Climb and Water Breathing unlock other moves for a while, and Snared and Earthbound take them away. That's **64 status effects** in all.
- **Allow State and Block State modifiers** work with any Animal Controller state, so you can make your own effects like these.
- **Wind Gem** item, and a **Flight Range** in the demo (off by default).
- **Your screens theme survives updates.** The theme you pick for the screens is remembered in your project settings and put back automatically if an update brings back the default one. Coming from 3.0.0? If your screens went back to the default theme, the Helper's Screens & Themes page offers **Use my theme**.
- **Hotbar on or off.** Making a game without a hotbar? Untick **Hotbar** on the Inventory Loadout Controller. It disappears, and its keys and the D-pad go back to the character. A game can also switch it on later with `SetHotbarEnabled`.
- **Match template.** If your character differs from Malbers' Super Item template, the Helper's Health page offers **Match template…**, where you pick which parts to take or say it's on purpose.

### QuestForge (optional)

- **Switches itself on, on every platform.** Inventory V3's side of the integration now turns on by itself when QuestForge is in the project, and fills in any platform that's missing, iOS included. You can still turn it off from the Helper.
- **Checks your QuestForge version first.** With an older QuestForge the integration stays off, so your project keeps compiling, and Inventory V3 asks you to update both products in the Package Manager. It turns itself on once QuestForge is up to date. Nothing in your scenes is lost in the meantime. Your own scripts can keep using the `MALBERS_QUESTFORGE` symbol.
- **Turn-ins wait until the player can pay:** the quest stays active until the player has everything, then takes it all as it completes. Nothing is ever taken later.
- **Saves together with QuestForge** (QuestForge Save Link): quests load with the slot, when the slot changes and when the player goes back to a save. Quest and reputation changes trigger Inventory V3's autosave.
- **Inventory V3 objectives in the quest editor:** Has Items, Has Currency, Is Equipped and the others appear under *Add Objective > From other packages*, and you can edit their settings there.
- **Vendor reputation:** prices, refusals and locked stock follow QuestForge standing, and trading can raise it. A vendor whose character QuestForge doesn't know now uses their faction's reputation.

### Fixes

- **Dead animals' bags:** Animal Controller switches off everything on an animal that dies, so its saddlebags couldn't always be searched. They can now.
- **Animal Controller's late-October 2026 update:** shields, evades, Damage To Stat and cheat-death effects (such as Reborn) stopped taking hits, so a guarded player took no damage at all. They work again with both the new and older Animal Controller builds.
- **Unity 6.5 and newer:** fixed the compile errors about `GetInstanceID` ("Use GetEntityId instead").
- **QuestForge turn-ins** could complete a quest without taking the items, then take them later whenever the player had them again.
- **Going back to a save** on the same slot restored the inventory but not the quests.
- **Quest progress** could be overwritten by an autosave while a slow scene was still loading it (QuestForge Save Link).
- **Reputation changes showed twice** when the notifications bridge was in use.
- **The demo's quests** stayed in QuestForge's Quest Manager after leaving the demo scene.
- **The demo's quest progress** could be missing from the save after leaving the demo scene, depending on the Unity version.
- **Spell enchantments** added while the game was running shared one cooldown.
- **Ground Runner** spell trails could pass through walls taller than 1.5 m.
- **Traps, updrafts and other effect zones** reached characters from up to 20 m away, because a character's targeting sphere counted as its body. Only walking in counts now.
- **QuestForge "Use item" objectives** could miss every use, depending on the order things started up.
- **The demo's quests** could replace QuestForge's own Quest Manager and save system, in the demo scene or in the next scene.
- **Heavy attacks that break a guard** were counted twice on a character with a shield, evade or cheat-death effect. Pure damage was too.
- **Headshots and other weak spots** didn't count extra on a shielded character.
- **A new game** started in the same session could begin with the last game's quests (QuestForge Save Link).
- **Quests could be lost** when the first scene loads another one straight away (QuestForge Save Link).
- **Effect zones that apply once** could ignore a character's next visit if its collider was switched off inside.

---

## 3.0.0 — First release (11 October 2026)

Inventory V3 is a new inventory system for Malbers Animal Controller, rebuilt from the ground up. It isn't an update to Inventory V2, and it doesn't need V2 in the project. It gives your Animal Controller character a complete inventory: equipment, a hotbar, chests, shops, loot, crafting, upgrades, status effects and saves. It works with keyboard, mouse or gamepad, and you can set it up in one click.

### Requirements

- **Unity 6** or newer.
- **Malbers Animal Controller.** Horse AnimSet Pro works too, but isn't required.
- **A render pipeline:** URP or HDRP. The Built-in pipeline isn't supported.
- **Unity packages:** Input System, uGUI (which includes TextMesh Pro) and Cinemachine. When you import the package, Unity offers to install any that are missing.
- **TextMesh Pro Essential Resources:** use *Window > TextMeshPro > Import TMP Essential Resources* if the project doesn't have them yet.
- **QuestForge** is optional. The integration switches itself on when QuestForge is in the project, and off when it isn't.

### Getting started

1. Open **Tools > Malbers Animations > Inventory V3 > Helper** (Ctrl+Shift+I).
2. In a new scene, press **Set up a test scene with Steve**. You get Animal Controller's test scene with the inventory screens, controls and saves wired up, plus a chest, a shop and some gold to try.
3. Or put your own Animal Controller character in a scene, select it, and press **Add Inventory V3 for the selected character**. Everything is added as one Undo step.
4. Open the demo scene `InventoryV3/Scenes/InventoryV3Demo` to see every feature in one place.

---

## Highlights

- **One-click setup** from the Helper window, with a health check that finds problems and offers to fix them.
- **Built for Animal Controller and Super Item.** Swords, shields, two-handers, dual wielding, bows, crossbows and guns all equip and fight through Malbers' own systems.
- **A complete, restyled interface:** inventory, loadout, chests, shops, loot, wallet, hotbar, HUD and notifications. It's themeable, and works with keyboard and mouse or a gamepad.
- **Crafting stations** for crafting, enhancing, socketing, enchanting, salvaging and repairing, with timed crafting queues.
- **57 status effects, 15 reactions and 20 spell enchantments**, with polished particle effects.
- **Loot with no wiring:** enemies drop loot when they die, with rarity beacons and lootable bodies.
- **Saves that follow the player between scenes**, with save slots, backups and validation.

---

## Features

### Helper window
- **Home** always shows the next step, with Fix buttons.
- **Create:** make items, weapons, ammo, armour, recipes, stations, shops, loot tables, status effects, enchantments and more from ready-made templates. Each gets its own ID and is added to the right catalog for you.
- **Library:** every piece of content in one searchable list. Edit it in place, see where it's used, and fix problems.
- **Scene:** add chests, shops, crafting stations, pickups, loot drops, loot spawners and effect zones.
- **Health:** a project and scene check with **Fix** and **Fix all**.
- **Play Test:** give yourself items and money, try any status effect, and open any screen.
- **Find anything (Ctrl+K)**, a **Tools** page that explains every maintenance command, and a **Got a Bug?** page that collects your setup details for a support report.

### Inventory and equipment
- **Every item keeps its own identity.** Two identical swords keep their own durability and upgrades through chests, drops, sales and saves.
- **One bag with category tabs and limits**, sorting, stack splitting and drag and drop. Every change fully succeeds or changes nothing.
- **Loadout screen** with an item picker, comparisons and a summary.
- **Paired armour:** one pair of boots, gloves, greaves, bracers or pauldrons covers both sides as a single item.
- **Hotbar** that you can use from gameplay, plus **Swap Hands** without opening the inventory.
- **Carry weight:** carrying too much slows the character, or blocks the pickup if you prefer.
- **Item actions,** with no code: heal, buff, cure, learn a recipe, give items or currency, roll loot, upgrade another item (scrolls, whetstones, repair kits), enlarge the bag, teleport, spawn a prefab, raise a Malbers event, or start a QuestForge quest.

### Super Item weapons, bows and ammo
- **Works directly with Malbers Super Item.** You don't need the Weapon Manager.
- **Damage and critical bonuses** from items and upgrades apply to the weapon in hand, and the item screen shows what a hit really deals.
- **Bows, crossbows and guns** work unedited. Ammo types (arrows, bolts, bullets), choosing which ammo to fire, a HUD ammo counter, and arrows you can recover.

### Crafting and upgrades
- **Crafting stations** with Instant, Hold or Timed crafting, and a cooking minigame.
- **Timed crafting queues** keep running while you're away, with an output tray to collect from.
- **Station tiers and add-ons**, recipe discovery, and a recipe tracker you can pin to the HUD.
- **Enhancement (+1, +2…)**, **gem sockets** with gem combining, **runes and rune words**, **enchanting**, **salvage** and **repair**.
- **Upgrade popups** show exactly what changed, and failures are clearly shown as failures.

### Status effects and spells
- **57 status effects**, from Burning, Poisoned and Stunned to Barrier, Ward, Vampirism and Last Stand. Each has its own icon and particles.
- **Shields, evades and cheat-death effects** that really absorb hits on Malbers characters.
- **Triggers:** effects can fire on hit, when struck, on a kill, at low health, or on a hit that would kill. Plus bonus damage and effects that chain to nearby enemies.
- **15 reactions,** for example Soaked + Shocked = Electrocuted, and Frozen + a hit = Shatter.
- **20 spell enchantments:** tornadoes, fire trails, lightning strikes, novas, homing projectiles and more. Each casts at a moment in combat: a swing, a combo finisher, a hit, landing from a height, and so on.
- **Multishot** for bows and guns.
- **Screen effects** (Blinded, Drunk, Dizzy and others) that respect Reduce Motion and a Reduce Screen Effects option.
- **Resistances and immunities** by effect or by tag, shown on the character and over enemies' heads.
- **The Effects Codex** explains every effect, enchantment and reaction in the game.

### Shops, currency and loot
- **Vendors** keep their own stock between visits, offer buyback and dynamic prices, and explain why you can't buy or sell something.
- **Multiple currencies,** with exchange, caps and a wallet screen.
- **Loot tables** with item, currency and nested-table rows. Upgraded gear can roll its own enhancement, gem and enchantment. The editor has **Test roll** and **Simulate 1,000**.
- **Loot Drop:** add it to an enemy and it drops loot when the enemy dies. Bodies become lootable, and crates burst their loot onto the ground.
- **Rarity beacons, drop bursts, and hold-to-take-all.**

### Interface, controls and accessibility
- **Themes:** recolour the whole UI from one asset, even while the game runs. Four sample themes are included: QuestForge, Ember, Glacier and High Contrast.
- **Tooltips** for mouse and keyboard players. Hold Left Alt for more detail, and greyed-out buttons explain why they're greyed out.
- **Notifications by category,** each with its own icon, colour and sound. Repeated messages merge.
- **Full gamepad support** with rebindable controls. Button prompts follow the device you last used, and the right stick scrolls long details.
- **Accessibility:** responsive layout with safe-area support, text ready for translation (string table export), screen-reader announcements, reduced motion, and contrast-checked colours.

### Saving
- **One save per slot** holds the player and every scene they've visited: chests, shops, loot, pickups, crafting queues and status effects.
- **Scene doors** save before loading the next scene.
- **Automatic backups,** validation before loading, files written safely, and optional authenticated encryption with your own secret.

### QuestForge (optional)
- **Objectives:** Has Items, Has Currency and Is Equipped. Plus item turn-ins and quest rewards that need no wiring.
- **QuestForge dialogue** can open vendor conversations.
- **QuestForge and Inventory V3 hand screens over to each other cleanly.**

### Demo
- **A field camp** with crafting stations, three vendors, chests, practice dummies and loot.
- **A Spell Range** with every spell enchantment on a rack.
- **A Reactions Range** and traps.
- **A second scene** (`InventoryV3Demo_Dungeon`) that shows saves carrying between scenes.

---

## Under the hood

- **Separate assemblies** for runtime, editor and the Malbers integration. The package needs nothing outside Animal Controller and the Unity packages above.
- **Over 800 automated tests:** 598 EditMode and 232 PlayMode.
- **The HUD and status displays don't allocate memory every frame.**

## Coming from Inventory V2

Inventory V3 is a fresh start, so V2 content isn't upgraded in place. The **V2 Migration** window (*Tools > Malbers Animations > Inventory V3 > V2 Migration*) imports your V2 items, recipes, loot tables and saves into V3 assets. You can remove V2 afterwards. V3 doesn't depend on it.
