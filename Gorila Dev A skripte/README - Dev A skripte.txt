GORILA I GLJIVE - DEV A SKRIPTE + ZAJEDNICKI CORE
Unity 2021.3+ ili Unity 6, radi i sa starim Input Managerom i sa novim Input System-om.

==============================================================
1. STA JE U PAKETU
==============================================================

Core (ZAJEDNICKO - prvo ovo commit-uj i push-uj da drug povuce):
  GameEvents.cs     svi dogadjaji u igri + enum-i GameState i EffectType
  Contracts.cs      interfejsi IDamageable, IPickupBarrel, ISwapParticipant
  GameConfig.cs     svi brojevi (ScriptableObject)
  InputReader.cs    tastatura na jednom mestu (+ InvertX za ogledalo)
  Rb2DExt.cs        rb.GetVel() / rb.SetVel() - radi i u Unity 6

Dev A:
  Player/PlayerController.cs   hod po kosini, skok, penjanje, Launch, zamena mesta
  Player/PlayerStats.cs        zdravlje, glad, neranjivost (IDamageable)
  Player/PlayerCarry.cs        hvatanje bureta, strelica, bacanje, formula stete
  Player/ThrownBarrel.cs       baceno bure, pogadja gorilu
  Player/PlayerAnimation.cs    postavlja hasBarrel i isClimbing u Animatoru
  World/Climbable.cs           merdevine / lijane
  World/Mushroom.cs            pecurka
  World/MushroomSpawner.cs     stvara pecurke na platformama
  Game/GameManager.cs          stanja igre, nivoi, skor, rekord
  UI/HUDBinder.cs              povezuje UI dizajnerov HUD sa dogadjajima
  UI/MenuBinder.cs             paneli Title / Win / GameOver i dugmici
  UI/DamagePopup.cs            broj stete koji odleti

Test (samo dok Dev B ne zavrsi svoje, posle obrisi):
  Test/TestBarrel.cs   bure koje uvek miruje -> testiras hvatanje
  Test/TestBoss.cs     lazna gorila sa HP-om -> testiras gadjanje

Ubacivanje: iskopiraj folder Assets/_Project u Assets tvog projekta.


==============================================================
2. PODESAVANJA PROJEKTA (jednom, zajedno sa Dev B)
==============================================================

Tags:   Player, Boss
Layers: Player, Platform, Ladder, Barrel, ThrownBarrel, Boss, Pickup

Physics 2D -> Layer Collision Matrix (ostalo iskljuci):
  Player       <-> Platform, Ladder, Barrel, Boss
  Barrel       <-> Platform, Player
  ThrownBarrel <-> Boss                (NE sa Platform - prolazi kroz grane)
  Pickup       <-> Platform            (pecurka padne ako se grana odlomi)

GameConfig:
  Project -> desni klik -> Create -> Gorila -> Game Config
  Sacuvaj TACNO kao: Assets/_Project/Resources/GameConfig.asset
  Brojeve menjate u Inspectoru, ne u kodu.

Font: TMP font mora da ima slova č ć š ž đ (Latin Extended).
Default LiberationSans SDF ih nema -> UI dizajner neka ubaci font
koji ih ima (ili Dynamic atlas), inace ce biti kvadratici.


==============================================================
3. PLAYER OBJEKAT
==============================================================

Player  (tag Player, layer Player)
  Rigidbody2D: Dynamic, Gravity Scale 3, Freeze Rotation Z,
               Interpolate, Collision Detection Continuous
  CapsuleCollider2D + Physics Material 2D sa Friction = 0
  PlayerController, PlayerStats, PlayerCarry, PlayerAnimation
  |- Visual         SpriteRenderer + Animator
  |- GroundCheck    prazan objekat tacno ispod stopala
  |- ThrowPoint     prazan objekat iznad glave
  |- ArrowPivot     prazan objekat iznad glave
  |    |- Arrow     sprite strelice koji gleda NAGORE, pivot na dnu
  |- CarriedBarrel  sprite bureta iznad glave
  |- DamagePreview  (opciono) TextMeshPro tekst, npr. "STETA 32"

PlayerController: Ground Check = GroundCheck, Ground Mask = Platform,
                  Visual = Visual, Carry = PlayerCarry
PlayerCarry: Thrown Barrel Prefab, Throw Point, Arrow Pivot, Carried Visual,
             Damage Preview, Barrel Mask = Barrel
PlayerStats: Visual (trepce posle udarca)
PlayerAnimation: Animator = Visual


==============================================================
4. ANIMATOR (idle / barrel / climb)
==============================================================

Parametri (Bool): hasBarrel, isClimbing
Kod svakog frejma upisuje tacne vrednosti, a Animator bira stanje:
  hasBarrel true                     -> barrel (i dok se penje)
  hasBarrel false, isClimbing true   -> climb
  oba false                          -> idle

Prelazi (Has Exit Time = OFF, Transition Duration = 0):
  idle   -> barrel : hasBarrel == true
  barrel -> idle   : hasBarrel == false  i  isClimbing == false
  idle   -> climb  : isClimbing == true
  climb  -> idle   : isClimbing == false i  hasBarrel == false
  climb  -> barrel : hasBarrel == true
  barrel -> climb  : hasBarrel == false  i  isClimbing == true

Napomena: kod barrel -> idle dodaj i uslov isClimbing == false,
inace kad pusti bure na merdevinama ode u idle pa tek onda u climb.

Climb animacija se sama pauzira kad igrac stoji na merdevinama
(iskljuci "Pause Climb When Still" ako ne zelis).
Opciono, ako dodate: speed (Float) i isGrounded (Bool) se postavljaju sami.


==============================================================
5. OSTALI PREFABI
==============================================================

ThrownBarrel prefab (layer ThrownBarrel):
  Rigidbody2D Dynamic, CircleCollider2D sa Is Trigger, sprite bureta,
  skripta ThrownBarrel. Prevuci ga u PlayerCarry -> Thrown Barrel Prefab.

Merdevine / lijane (layer Ladder): BoxCollider2D + Climbable.
  Kolajder od povrsine DONJE platforme do 0.3 IZNAD povrsine GORNJE
  (zuta linija u Scene prozoru = povrsina gornje platforme).

Pecurka prefab: sprite + Mushroom (+ Rigidbody2D i mali kolajder na layeru Pickup).
MushroomSpawner: prazan objekat na sredini mape, Area Size da pokrije mapu,
  Platform Mask = Platform, Prefabs = pecurke, No Spawn Zones = gorilina kucica.

GameManager: prazan objekat u sceni sa skriptom GameManager.

UI (Canvas koji pravi UI dizajner):
  HUDBinder stavi na objekat koji je UVEK aktivan (npr. sam Canvas),
  NE na HUD panel koji se gasi - inace propusti pocetne vrednosti.
  Trake su Image sa Image Type = Filled.
  MenuBinder: paneli Title, Win, GameOver, HUD root i dugmici.


==============================================================
6. ZA DEV B - STA TREBA DA URADI DA SE SVE POVEZE
==============================================================

Bure (Barrel, layer Barrel):
  - implementira IPickupBarrel: IsResting = true kad je stalo, PickUp() ga ukloni
  - kad udari igraca: other.GetComponentInParent<IDamageable>().TakeDamage(GameConfig.I.barrelDamage)

Gorila (tag Boss, layer Boss, ima Collider2D):
  - GorillaHealth implementira IDamageable
  - u Start i posle svakog udarca: GameEvents.RaiseBossHealthChanged(hp, max)
  - kad padne: GameEvents.RaiseBossDied()
  - HP: GameConfig.I.bossMaxHealth + (GameManager.Level - 1) * GameConfig.I.bossHealthPerLevel
  - GorillaController implementira ISwapParticipant
  - gorilino bure u zameni: TakeDamage(GameConfig.I.gorillaThrowDamage) na igracu

Efekti:
  - EffectManager slusa GameEvents.MushroomEaten i pokrece nasumican efekat
  - na pocetku/kraju: GameEvents.RaiseEffectStarted(tip, trajanje) / RaiseEffectEnded(tip)
  - ogledalo: InputReader.InvertX = true (na kraju false)
  - zamena: igrac.EnterSwap(pozicija na gorilinoj platformi), gorila.EnterSwap(pocetak igraca);
            na kraju oba ExitSwap()
            (igrac: GameObject.FindWithTag("Player").GetComponent<ISwapParticipant>())
  - merdevine: samo gasi/pali i pomeraj objekte sa Climbable - igrac se sam pusti
  - kad gorila ne treba da radi (meni, kraj): proveri
    GameManager.Instance.State == GameState.Playing

Poruke na ekranu (bilo ko): GameEvents.RaiseToast("tekst")


==============================================================
7. BRZI TEST BEZ DEV B
==============================================================

Test_A scena:
  - par platformi (sprite + BoxCollider2D na layeru Platform, moze i koso)
  - jedne merdevine (Climbable)
  - Player
  - par TestBarrel objekata (layer Barrel)
  - TestBoss (tag Boss, layer Boss)
  - GameManager, MushroomSpawner sa jednom pecurkom
Pritisni Enter -> hodaj, penji se, X kod bureta, X za bacanje,
u Console vidis "TestBoss: -32 (ostalo 118)".
