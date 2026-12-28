ARTERIAL 0.4.0 - Blade & Sorcery mod (PC VR, made for game version 1.4.1)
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
  - Open arteries cost enemies health. As the blood runs out they slow down, stagger, collapse and die.
    Shallow cuts ooze but do no extra damage.
  - Press on a wound to slow it to a quarter: grab the body there, or squeeze your empty hand on it.
    Grabbing the neck still strangles, as in the normal game.
  - Slash a neck, and the enemy drops what they hold, clutches their neck, slowly sinks to their knees and bleeds out
    there, in about 12 seconds. The first cut leaves them half their health for this, however hard you hit.
    Cutting the head off still kills at once, and so can the next hit.
  - Works on enemies and dead bodies, not on you.

Settings, in the book under Mods > Arterial
  Mod enabled          On or Off.
  Spurt strength       25% to 200%. How much blood a spurt throws, and how far.
  Bleeding duration    25% to 200%. Longer also means a slower death.
  Blood loss damage    Off to 200%. At 100% one open artery kills an unhurt enemy in about 50 seconds, sooner if they
                       are already hurt. Below 100% an unhurt enemy can survive it.
                       Off: bleeding only shows, and nobody clutches their neck or kneels.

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
  bash game-test/run.sh <new name> neck|body|bleed|press|after     cuts enemies in the real game and takes pictures (moves your other mods aside, then back)
