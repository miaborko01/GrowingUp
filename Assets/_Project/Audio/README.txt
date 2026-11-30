GROWING UP - AUDIO SLOTS
========================

Put your real audio files in this folder (Assets/_Project/Audio/), then drag each clip onto the
"AudioClip" field of the AudioSource named below (Hierarchy path in the Forest scene).

Every other slot currently has a synthesised placeholder (ProceduralAudio
component, "Keep Existing Clip" = on). As soon as you assign a real clip, the placeholder is skipped.

REAL RECORDINGS (in this folder). The *_Loud.wav files are louder copies (soft-limited) of the
original mp3s next to them; the 3D ones are mono.
  World/House/VO_Mother_HaveFun             VO_Mother_HaveFun_Loud.wav  "Go have fun, sweetheart, don't be late!"
                                            (subtitle centred while she speaks; reused with echo in the
                                             transformation)
  World/House/DoorHinge/SFX_DoorClose       SFX_DoorSlam_Loud.wav  door slams right after the mother's line.
                                            HouseDoor "Close Sound Impact" = 0.45 s = the bang in the clip.
  World/House/DoorHinge/DoorHandle/SFX_DoorOpen   SFX_DoorOpen_Loud.wav  the adult chooses to open the door
                                            at the end (EndingSequence: reach for the handle / B = walk away)
  World/House/Teddy (childhood toy)/SFX_ChildLaughter_Teddy   SFX_TeddyBoyGiggle_Loud.wav  boy giggling
                                            while the child holds / shakes / hugs the teddy (fades on release)
  World/Interactions/FairyRingBerries/SFX_FairyRingChimes     SFX_FairyRingChimes_Loud.wav  when the child
                                            steps into the fairy ring (fades out when growing up starts)
  World/Ambience/Doves (child)/SFX_Dove_0..3                  AMB_MourningDove.mp3  single dove calls at
                                            random times, child only (RandomCalls plays one of the 5 calls in
                                            the clip each time) - the opposite of the adult's owls
  [BuildingBlock] Camera Rig/.../TransformFX/SFX_ChildrenLaughter   SFX_ChildrenGiggling_Loud.wav  children
                                            giggling during the transformation, overlapping the mother's echo
                                            and the shimmer
  Story/TutorialHints (SFX_HintPopUp, created at runtime)   SFX_HintPopUp.mp3  every time a hint card appears
  Story/TutorialHints (SFX_LevelComplete, created at runtime) SFX_LevelComplete.mp3  once when the CHILD finishes a
                                            mandatory task (log, river, bush); never for the adult
  While the mother speaks and the door slams, the intro dips the music to 20% and nature sounds to 60%
  (IntroSequence -> Ducking).

PLACEHOLDERS - replace when you have better sounds
  World/Forest/Mushrooms (touch me)/SFX_MushroomBling          a touched mushroom lights up
  World/Interactions/FairyRingBerries/FairyRing (mushrooms)/SFX_MushroomBling
  World/Interactions/Log/SFX_RockScrape                        dragging a rock
  World/Interactions/DandelionField/Dandelion_N/SFX_DandelionWhoosh   blowing a dandelion (one per dandelion)
  World/Interactions/RiverCrossing/SFX_Splash                  child falls in the river
  World/Interactions/BushTunnel/SFX_BranchesRustle             adult pulls the branches aside
  World/Interactions/RiverCrossing/Bridge (adult) - uses SFX_Splash when a log lands in the river
  World/Interactions/AdultDusk/SFX_MosquitoBuzz                mosquitoes around the adult's head
  World/Interactions/AdultDusk/SFX_Owl_0..3                    single owl calls at dusk (adult only, played at random times by RandomCalls)
  World/Interactions/FairyRingBerries/SFX_BerriesAppear        glowing berries appear on the bush
  World/Interactions/FairyRingBerries/SFX_BerryCrunch          eating the berry


PLAYER BODY SOUNDS (part of the player: [BuildingBlock] Camera Rig/PlayerAge/PlayerSounds)
  SFX_Footstep            one footstep on dirt/grass (played per stride; higher and lighter for the child)
  SFX_StoneHop            landing on a stepping stone / rock after a jump
  SFX_CrawlLeaves         crawling / leaves rustling while moving through the bush (loop)

TRANSFORMATION (part of the player: [BuildingBlock] Camera Rig/PlayerAge/Perception/TransformFX)
  VO_Mother_Echo          echo of the mother's line (VO_Mother_HaveFun_Loud.wav, echo + cave reverb filters)
  SFX_ChildrenLaughter    children giggling (real recording, see above), faded in/out over the transformation
  SFX_TransformShimmer    magical shimmer that sinks and darkens

MUSIC (part of the player) - or set them in Settings/AgeSettings.asset -> Child/Adult -> Music
  [BuildingBlock] Camera Rig/PlayerAge/Perception/Music_Child_Playful   playful child music
  [BuildingBlock] Camera Rig/PlayerAge/Perception/Music_Adult_Drone     adult (volume 0 = music off)

AMBIENCE (world)
  World/Ambience/Wind, World/Ambience/Birds_0..5, World/River/RiverSound_0..2
