GORILA I GLJIVE - DEV B SKRIPTE
Unity 2021.3+ ili Unity 6. Skripte su prekompajlirane protiv Unity 6000.6 (editor i build) bez gresaka.

==============================================================
1. STA JE U PAKETU
==============================================================

Barrels/
  Barrel.cs             bure: kotrlja se niz kosine, pada, ponekad stane i uspravi se,
                        povredi igraca, igrac ga hvata kad miruje (IPickupBarrel)
  Fire.cs               vatra na dnu mape, spaljuje burad
Gorilla/
  GorillaController.cs  gura burad levo/desno, zamena mesta (hod dole + bacanje u luku),
                        pad posle smrti (ISwapParticipant)
  GorillaHealth.cs      HP gorile (IDamageable), treptanje, BossHealthChanged / BossDied
  GorillaBarrel.cs      bure koje gorila baca u luku dok traje zamena
Map/
  PlatformSegment.cs    deo grane: one-way, Crack / Break / Restore za zemljotres
  LadderSlot.cs         mesto gde merdevine smeju da stoje (gizmo + samo se izmeri)
  WorldEvents.cs        Dev B dogadjaji kojih nema u GameEvents (za zvuk)
  WorldUtil.cs          sitne pomocne funkcije (ko je igrac, kamera, Animator...)
Effects/
  EffectManager.cs      posle pecurke bira i vodi nasumican efekat
  CameraFX.cs           tresenje i okretanje kamere naopacke
  SwapEffect.cs         zamena mesta igrac <-> gorila
  LadderShuffle.cs      merdevine nestanu i pojave se na drugim slotovima
  Earthquake.cs         zemljotres: tresenje, grane pucaju, padaju ostaci
  Debris.cs             ostatak koji pada tokom zemljotresa
Audio/
  SoundBinder.cs        slotovi za zvukove, sve povezano sa dogadjajima

Izmenjen zajednicki fajl: Core/GameConfig.cs - nova polja SAMO ispod "Dev B - ..." zaglavlja
(bure, gorila, efekti, zvuk). Javi Dev A zbog merge-a.

Ubacivanje: iskopiraj folder Assets/_Project iz ovog paketa u Assets projekta
(spaja se sa folderom od Dev A). Postojeci GameConfig.asset sam dobije nova polja
sa podrazumevanim vrednostima.


==============================================================
2. PODESAVANJA PROJEKTA
==============================================================

Isto kao kod Dev A (tagovi Player/Boss, layeri, Collision Matrix). Dev B ne trazi nista novo:
  - vatra ne treba poseban layer (sama proverava sta je u njoj)
  - gorilino bure i ostaci zemljotresa su TRIGGER na layeru Barrel (prolaze kroz grane)
Proveri da su ISKLJUCENI: Barrel <-> Ladder (burad ignorisu merdevine) i Barrel <-> Barrel.

Kamera mora da vidi bar DNO mape: sve sto padne ispod donje ivice ekrana nestaje.


==============================================================
3. PREFABI (dok nema grafike - obojeni krugovi i kocke)
==============================================================

Barrel  (layer Barrel)
  Rigidbody2D: Dynamic, Gravity Scale 2, Interpolate, Collision Detection Continuous
  CircleCollider2D: radius ~0.4, NIJE trigger (Physics Material nije obavezan,
                    skripta sama stavi materijal bez trenja)
  Barrel
  |- Visual   SpriteRenderer + Animator (vidi 4.)
  Za test hvatanja: bure prevuceno u scenu sa "Start Resting" = true odmah miruje.

GorillaBarrel  (layer Barrel)
  Rigidbody2D: Dynamic, Gravity Scale 1.5, Interpolate
  CircleCollider2D: radius ~0.35, Is Trigger
  GorillaBarrel + sprite bureta

Debris  (layer Barrel) - napravi 2-3 varijante (kamen, parce grane)
  Rigidbody2D: Dynamic, Gravity Scale 1.5
  mali BoxCollider2D ili CircleCollider2D, Is Trigger
  Debris + sprite

Gorilla  (tag Boss, layer Boss) - PIVOT KOD STOPALA
  Rigidbody2D: Kinematic, Interpolate
  BoxCollider2D (ili Capsule) preko tela, NIJE trigger
  GorillaController: Barrel Prefab, Gorilla Barrel Prefab, Left Spawn, Right Spawn
  GorillaHealth
  |- Visual      SpriteRenderer + Animator, podignut tako da su stopala na y = 0
  |- LeftSpawn   prazan objekat ~1.2 levo i ~0.5 iznad poda kucice
  |- RightSpawn  isto, desno
  GameConfig.bossAimOffset (0, 1.5) = centar gorile iznad pivota. Ako gorila nije
  visoka ~3 jedinice, promeni bossAimOffset (zuta kugla na gizmu gorile = gde igrac cilja).
  Kucica NE sme da bude dete gorile (GorillaHealth bi bojio i nju kad trepce).

PlatformSegment  (layer Platform)
  SpriteRenderer (Draw Mode Tiled, sirina 4-6) + BoxCollider2D velicine sprite-a
  PlatformSegment (PlatformEffector2D doda i podesi sam - one-way odozdo)
  Rotacija Z +-2 do 4 stepena za kosinu. canBreak = false za kucicu, most i najdonju granu.

Merdevine (komponenta Climbable je od Dev A, B ih postavlja)  (layer Ladder)
  root: BoxCollider2D + Climbable. Pozicija root-a = DNO merdevina (na donjoj grani).
  |- Visual  SpriteRenderer, Draw Mode = Tiled, sprite pivot = Bottom (Sprite Editor),
             lokalna pozicija (0, 0). Visina sprite-a i kolajder se podese sami sa slota.

Fire  (layer Default - NE Platform)
  BoxCollider2D ~2 x 1.5 preko plamena (postaje trigger sam) + Fire + sprite/animacija.
  Stavi ga na NIZI kraj najdonje grane, da burad upadnu u njega.


==============================================================
4. ANIMATORI (kod samo postavlja parametre; bez Animatora sve radi)
==============================================================

Gorila - parametri: Throw (Trigger), Hit (Trigger), Dead (Bool)
  Stanja: Idle (default), Throw, Hit, Dead
  Any State -> Throw : Throw          Throw -> Idle : Has Exit Time
  Any State -> Hit   : Hit            Hit   -> Idle : Has Exit Time
  Any State -> Dead  : Dead == true   (iskljuci "Can Transition To Self")
  Prelazi iz Any State: Has Exit Time OFF, Transition Duration 0 (pixel art).
  Bure se pojavi spawnDelay (0.25 s) posle Throw: podesi da se poklopi sa animacijom.

Bure - parametri: Rolling (Bool), Resting (Bool)
  Stanja: Roll (default, bure s boka), Upright (uspravno bure)
  Roll -> Upright : Resting == true      Upright -> Roll : Rolling == true
  Okretanje bureta radi Rigidbody, animacija samo menja sprite.

Imena parametara su u Inspectoru (polja "... Param") ako tim odluci drugacije (8.10).


==============================================================
5. SCENA MAIN (gradi Dev B)
==============================================================

Ideja kao u Donkey Kongu, ceo nivo na jednom ekranu (npr. kamera Size 9, PPU 16):
  - 5-6 spratova od PlatformSegment-a, razmak ~3 jedinice, cik-cak kosine:
    najdonji se spusta ka vatri, sledeci na suprotnu stranu, itd.
  - na NIZEM kraju svakog sprata ostavi ~2 jedinice prazno da bure padne na sprat ispod
  - segmenti jednog sprata: isti ugao, krajevi preklopljeni 0.05-0.1,
    sledeci segment niz kosinu ne sme biti visi (inace bure poskakuje)
  - vrh: kucica (ravni segmenti, canBreak = false) sa gorilom + most (canBreak = false)
  - HouseZone: prazan objekat sa BoxCollider2D (Is Trigger, layer Default) preko kucice
    -> MushroomSpawner.No Spawn Zones
  - Fire dole na nizem kraju najdonje grane; start igraca dole levo
  - merdevine: 1-2 po paru spratova; LadderSlot-ovi: 2-3 po paru spratova
    (floor = indeks donjeg sprata: 0 za najdonji par, 1 za sledeci...)
    Slot je dovoljno staviti PRIBLIZNO na donju granu: na startu se sam spusti i izmeri.
    Desni klik na LadderSlot -> "Izmeri sada" pokaze rezultat i u Editoru.
    Merdevine postavi priblizno na neki slot: na startu se same tacno namestaju (LadderShuffle).

Objekti u sceni:
  GameManager           (Dev A)
  MushroomSpawner       (Dev A) Area Size preko mape, No Spawn Zones = HouseZone
  Effects               EffectManager + SwapEffect + LadderShuffle + Earthquake
                        SwapEffect: Player Point = prazan objekat u kucici pored gorile,
                                    Gorilla Point = prazan objekat na startu igraca
                        LadderShuffle: Ladders prazno = nadje sve merdevine sama
                        Earthquake: Debris Prefabs
  SoundBinder           SoundBinder (zvukove prevlaci dizajner zvuka)
  Main Camera           Orthographic + Pixel Perfect Camera (PPU 16) + CameraFX
                        (CameraFX se doda i sam ako ga nema)
  Player                prefab od Dev A
  Gorilla               prefab (gore, u kucici)
  UI Canvas             UI dizajner + Dev A


==============================================================
6. TEST_B
==============================================================

Scena: 3 sprata od PlatformSegment-a (najdonji canBreak = false), 2 merdevine,
4-5 LadderSlot-ova, Fire dole, Gorilla gore na ravnom segmentu, Player (Dev A),
Effects, SoundBinder, Main Camera. Bez GameManager-a igra krece odmah.

Sta proveris:
  - gorila na 2-3 s gura bure levo/desno; bure se kotrlja nizbrdo, pada, okrece se,
    poneko stane uspravno i pred nestanak trepce; burad koja stignu do vatre izgore
  - bure koje se kotrlja udari igraca: igrac gubi 20 HP i bure se razbije
  - X pored bureta koje miruje -> uhvatis ga, X -> bacis na gorilu: gorila trepce crveno
  - Inspector, GorillaHealth -> desni klik na naslov -> "Test: -25 HP" / "Test: ubij gorilu"
    (gorila padne, efekat se prekine, posle 1.8 s pobeda ako postoji GameManager)
  - Inspector, GorillaController -> "Test: gurni bure sada"
  - Inspector, EffectManager -> "Test: Heal / Flip / Mirror / Swap / Ladders / Quake / prekini efekat"
  - Scene prozor: zeleni okviri = slotovi merdevina, narandzasti = grane koje mogu da puknu,
    narandzast okvir = vatra
  - zvuk: ubaci bilo koji klip u slot SoundBinder-a


==============================================================
7. GAMECONFIG - NOVA POLJA (Dev B), balans u Inspectoru
==============================================================

  barrelSpeedMin / Max        2 / 4     zalet bureta
  barrelMinRollTime           1.5       pre ovoga bure ne moze da stane
  barrelRestChance            0.12      sansa po sekundi da stane
  barrelRestLifetime          12        bure koje miruje nestane (0 = nikad)
  barrelBreaksOnHit           true      bure se razbije kad udari igraca
  gorillaThrowIntervalMin/Max 1.8 / 3.5 razmak izmedju buradi
  gorillaThrowSpeedupPerLevel 0.15      interval / (1 + 0.15 * (nivo - 1))
  swapGorillaWalkSpeed        1.5
  swapGorillaThrowInterval    1.6
  swapGorillaArcHeight        2         vrh luka iznad vise tacke (gorila / igrac)
  healAmount                  15
  laddersHiddenTime           1         koliko su merdevine nevidljive
  quakeSegmentsToBreak        4
  quakeDebrisCount            6
  debrisDamage                10        0 = ostaci ne nanose stetu
  quakeShakeStrength          0.15
  strongHitThreshold          30        od ove stete jak zvuk pogotka


==============================================================
8. ZA DEV A
==============================================================

  - GameConfig.cs: dodata polja ispod "Dev B - ..." zaglavlja (bure, gorila, efekti, zvuk).
  - Pravi Barrel i GorillaHealth rade: TestBarrel i TestBoss mogu da se obrisu
    (u istoj sceni ne sme da ostane TestBoss sa tagom Boss pored prave gorile).
  - Kod Dev A nije trebalo menjati.
  - Za potvrdu: one-way grane preko PlatformEffector2D (8.4), imena Animator
    parametara Throw/Hit/Dead i Rolling/Resting (8.10), princeza (8.2).
  - Predlog: HUDBinder.bigHitThreshold da cita GameConfig.I.strongHitThreshold,
    da broj stete i jak zvuk pogotka uvek budu uskladjeni.
