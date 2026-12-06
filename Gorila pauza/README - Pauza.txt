GORILA I GLJIVE - PAUSE EKRAN

Esc ili P (ili ikonica pauze gore desno) -> igra stane, preko nivoa se zatamni
i pojavi se kameni panel sa mahovinom (napravljen od vasih tile_middle /
tile_edge plocica), drvena dugmad sa obrucima kao bure i pecurka kao kursor.
Strelice biraju, Enter potvrdjuje, mis radi isto. Esc opet = nastavi.

Dugmad: NASTAVI, RESTART (isti nivo), KONTROLE, ZVUK: DA/NE (pamti se), IZADJI U MENI.
Izgled: pauza_mockup.png


==============================================================
1. STA JE U PAKETU
==============================================================

Sprites/UI/
  pauza_panel.png               kameni panel (9-slice, sve ivice 16)
  pauza_dugme_normal.png        drveno dugme (9-slice: L8 R8 T5 B5)
  pauza_dugme_selected.png      izabrano (crveni obruci, svetla ivica)
  pauza_dugme_pressed.png       pritisnuto
  pauza_dugme_disabled.png      neaktivno
  pauza_naslov.png              "PAUZA"
  pauza_kursor_pecurka.png      pecurka koja pokazuje izabrano dugme
  pauza_ikonica.png             dugme pauze za HUD
  natpis_*.png                  natpisi za dugmad (nastavi, restart, kontrole,
                                zvuk_da, zvuk_ne, izadji, nazad) + uputstvo ispod panela
  kontrole_naslov.png           "KONTROLE"
  kontrole_spisak.png           spisak tastera
  Natpisi su gotove slike u istom pixel stilu, pa ne treba poseban font
  (TMP podrazumevani font nema slova Đ/Č/Ć).

Scripts/ (ceo folder, zameni stari)
  NOVO:   UI/PauseMenuBinder.cs, UI/SelectOnHover.cs
  IZMENE: Core/GameEvents.cs   (GameState.Paused)
          Core/InputReader.cs  (PausePressed: Esc / P)
          Game/GameManager.cs  (Pause(), Resume(), RestartLevel())
  Javi Dev B-u da povuce Core: njegove skripte koje proveravaju
  State == Playing ce se same zaustaviti i u pauzi.


==============================================================
2. UVOZ SPRITE-OVA (jednom)
==============================================================

Prevuci folder Sprites/UI u Assets/_Project/Sprites/. Selektuj SVE nove slike
i u Inspectoru podesi:
  Texture Type      = Sprite (2D and UI)
  Pixels Per Unit   = 32            (isto kao vasi ostali sprite-ovi)
  Mesh Type         = Full Rect     (obavezno za Tiled)
  Filter Mode       = Point (no filter)
  Compression       = None
-> Apply

Ivice (9-slice) u Sprite Editoru (Inspector -> Sprite Editor -> Border):
  pauza_panel.png       L 16  R 16  T 16  B 16
  pauza_dugme_*.png     L 8   R 8   T 5   B 5      (sva cetiri dugmeta)

Canvas Scaler (na Canvas-u):
  UI Scale Mode               = Scale With Screen Size
  Reference Resolution        = 512 x 288
  Match                       = 0.5
  Reference Pixels Per Unit   = 32     <- bitno, inace su ivice pogresne velicine


==============================================================
3. HIJERARHIJA (velicine su u UI pikselima za 512x288)
==============================================================

Canvas                                  <- PauseMenuBinder ide OVDE (uvek aktivan)
 ├ HUD ... PauseIcon (Button, Image pauza_ikonica, Set Native Size, gore desno)
 └ PauseRoot (prazan, Stretch preko celog ekrana)          -> polje Pause Root
    ├ Overlay      Image, Stretch, boja #0A080E, Alpha 165 (zatamnjenje)
    ├ Panel        Image pauza_panel, Image Type = Tiled, 176 x 186, Pos (0, 5)
    │   ├ Sign     Image pauza_dugme_normal, Sliced, 104 x 26, Pos (0, 96)
    │   │   └ Title  Image pauza_naslov, Set Native Size, Pos (0, 1)
    │   ├ Info     (opciono) TMP tekst "NIVO 1   GEMOVI 250", Pos (0, 67)
    │   ├ BtnNastavi  Button, 132 x 20, Pos (0, 45)
    │   │   └ Label   Image natpis_nastavi, Set Native Size
    │   ├ BtnRestart  Pos (0, 19)   Label natpis_restart
    │   ├ BtnKontrole Pos (0, -7)   Label natpis_kontrole
    │   ├ BtnZvuk     Pos (0, -33)  Label natpis_zvuk_da   -> polje Sound Label Image
    │   └ BtnIzadji   Pos (0, -59)  Label natpis_izadji
    ├ Selector     Image pauza_kursor_pecurka, Set Native Size, Pivot (1, 0.5)
    ├ Hint         Image natpis_uputstvo, Set Native Size, Pos (0, -102)
    └ ControlsPanel (iskljucen)  Image pauza_panel, Tiled, 176 x 150, Pos (0, 5)
        ├ Sign     Image pauza_dugme_normal, Sliced, 120 x 26, Pos (0, 78)
        │   └ Title  Image kontrole_naslov, Set Native Size
        ├ List     Image kontrole_spisak, Set Native Size, Pos (0, 8)
        └ BtnNazad Button 132 x 20, Pos (0, -52), Label natpis_nazad

Svako dugme (Button komponenta):
  Image (Target Graphic) = pauza_dugme_normal, Image Type = Sliced
  Transition = Sprite Swap
    Highlighted Sprite = pauza_dugme_selected
    Pressed Sprite     = pauza_dugme_pressed
    Selected Sprite    = pauza_dugme_selected
    Disabled Sprite    = pauza_dugme_disabled
  Navigation = Vertical
  Na Label slici iskljuci "Raycast Target" (da mis gadja dugme, ne natpis).

PauseMenuBinder polja:
  Pause Root, Controls Panel, Resume/Restart/Controls/Sound/Quit Button,
  Controls Back Button = BtnNazad, Hud Pause Button = PauseIcon,
  Sound Label Image = Label na BtnZvuk, Sound On Sprite = natpis_zvuk_da,
  Sound Off Sprite = natpis_zvuk_ne, Selector = Selector, Info Text (opciono)

U sceni mora da postoji EventSystem (Unity ga napravi uz Canvas). Ako koristite
novi Input System, na EventSystem-u klikni "Replace with InputSystemUIInputModule".


==============================================================
4. KAKO RADI
==============================================================

- Pauza vazi samo dok se igra (ne na naslovnom ekranu, CONTINUE?, pobedi, kraju).
- Time.timeScale = 0, pa staje sve: burad, gorila, glad, efekti pecuraka.
- RESTART ponovo ucitava isti nivo, sa skorom sa pocetka nivoa.
- IZADJI U MENI vraca na naslovni ekran (nivo 1, skor 0).
- ZVUK menja AudioListener.volume i pamti izbor u PlayerPrefs.
- Kad je otvoren panel KONTROLE, Esc prvo zatvori njega, pa tek onda pauzu.
- Mis preko dugmeta = izbor, pa pecurka prati i mis i strelice.
