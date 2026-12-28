ARTERIAL 0.2.0 - Blade & Sorcery mod (PC VR, made for game version 1.4.1)
By Bear992299
===========================================================================

What it does
  - A deep cut or stab to the neck, an arm or a leg opens an artery. It spurts in time with the victim's heartbeat.
  - The heart slows as blood is lost, so spurts get weaker and further apart until they stop:
    about 50 seconds for one open artery, about 25 for two, and about 8 after a killing blow.
  - Cutting off a head or a limb leaves a spurting stump.
  - Shallow cuts ooze for about 20 seconds. Deep wounds to the head, torso, hands and feet have no artery to hit,
    so they ooze too, but faster.
  - Fire blades seal the wound, so it doesn't bleed. Blunt weapons don't make wounds bleed.
  - Works on enemies and dead bodies, not on you. Only looks change: bleeding does no damage.

Turn it off in the book: Mods > Arterial.

Other blood mods
  They still make their own blood on the same wounds, so you get both. With Realistic Blood installed, turn off its
  "Artery Spurts" option to leave the spurting to Arterial.

Install
  Put the "Arterial" folder in BladeAndSorcery_Data\StreamingAssets\Mods.

If something looks wrong
  Every wound writes a line starting with [Arterial] in Player.log, with the body part and the speed of the blade.

Building
  .\build.ps1              makes build\Arterial.dll and Arterial.zip (needs the .NET SDK and the game)
  .\build.ps1 -Install     also copies the mod into the game
  dotnet run --project tests     checks the heartbeat without the game
  bash game-test/run.sh <new name> neck|body     cuts enemies in the real game and takes pictures (moves your other mods aside, then back)
