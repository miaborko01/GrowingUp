GROWING UP - AUDIO SLOTS
========================

Put your real audio files in this folder (Assets/_Project/Audio/), then drag each clip onto the
"AudioClip" field of the AudioSource named below (Hierarchy path in the Forest scene).

Every other slot currently has a synthesised placeholder (ProceduralAudio
component, "Keep Existing Clip" = on). As soon as you assign a real clip, the placeholder is skipped.

REAL RECORDINGS (in this folder)
  World/House/VO_Mother_HaveFun             VO_Mother_HaveFun_Loud.wav  "Go have fun, sweetheart, don't be late!"
                                            (subtitle shown centred while she speaks; the same clip is
                                             reused, with echo, in the transformation)
  World/House/DoorHinge/SFX_DoorClose       SFX_DoorSlam_Loud.wav  front door slamming behind the child,
                                            right after the mother's line. HouseDoor "Close Sound Impact"
                                            = 0.45 s = where the bang is in the clip, so it lands when the
                                            door hits the frame.
  The *_Loud.wav files are louder copies (about +6 dB, soft-limited) of the original mp3s next to them.
  While she speaks and the door slams, the intro dips the music to 20% and nature sounds to 60%
  (IntroSequence -> Ducking).

PLACEHOLDERS - replace when you have better sounds
  World/House/DoorHinge/DoorHandle/SFX_DoorLocked              adult tries the stuck/locked door
  World/Forest/Mushrooms (touch me)/SFX_MushroomBling          a touched mushroom lights up
  World/Interactions/FairyRingBerries/FairyRing (mushrooms)/SFX_MushroomBling
  World/Interactions/Log/SFX_RockScrape                        dragging a rock
  World/Interactions/DandelionField/Dandelion_N/SFX_DandelionWhoosh   blowing a dandelion (one per dandelion)
  World/Interactions/RiverCrossing/SFX_Splash                  child falls in the river
  World/Interactions/BushTunnel/SFX_BranchesRustle             adult pulls the branches aside
  World/Interactions/RiverCrossing/Bridge (adult) - uses SFX_Splash when a log lands in the river
  World/Interactions/AdultDusk/SFX_MosquitoBuzz                mosquitoes around the adult's head
  World/Interactions/AdultDusk/SFX_Owl_0..3                    single owl calls at dusk (adult only, played at random times by OwlCalls)
  World/Interactions/FairyRingBerries/SFX_BerriesAppear        glowing berries appear on the bush
  World/Interactions/FairyRingBerries/SFX_BerryCrunch          eating the berry

  World/House/Teddy (childhood toy)/SFX_ChildLaughter_Teddy     child laughing when the teddy is picked up / shaken

PLAYER BODY SOUNDS (part of the player: [BuildingBlock] Camera Rig/PlayerAge/PlayerSounds)
  SFX_Footstep            one footstep on dirt/grass (played per stride; higher and lighter for the child)
  SFX_StoneHop            landing on a stepping stone / rock after a jump
  SFX_CrawlLeaves         crawling / leaves rustling while moving through the bush (loop)

TRANSFORMATION (part of the player: [BuildingBlock] Camera Rig/PlayerAge/Perception/TransformFX)
  VO_Mother_Echo          echo of the mother's line (empty: uses VO_Mother_HaveFun's clip; echo + cave reverb filters)
  SFX_ChildrenLaughter    children laughing (placeholder: synthesised giggles)
  SFX_ChildrenVoices      children's voices playing (placeholder: synthesised babble, faded in/out)
  SFX_TransformShimmer    magical shimmer that sinks and darkens

MUSIC (part of the player) - or set them in Settings/AgeSettings.asset -> Child/Adult -> Music
  [BuildingBlock] Camera Rig/PlayerAge/Perception/Music_Child_Playful   playful child music
  [BuildingBlock] Camera Rig/PlayerAge/Perception/Music_Adult_Drone     adult (volume 0 = music off)

AMBIENCE (world)
  World/Ambience/Wind, World/Ambience/Birds_0..5, World/River/RiverSound_0..2
