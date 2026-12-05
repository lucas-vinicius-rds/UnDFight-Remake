# Créditos — UnDFight Remake

Projeto acadêmico / demonstrativo de jogo de luta **2.5D** em **Unity 6 (`6000.5.9f1`)** com renderização **Universal Render Pipeline (URP)**, simulação determinística de combate a **60 Hz** (`1 tick = 16,667 ms`, plano XY em `Z = 0`), sistema de física de cenário **NVIDIA PhysX Híbrido v2**, pipeline automatizado **Blender 5.2+ (`Python`)**, danças de vitória do **Adobe Mixamo** e trilha sonora customizada (*Samba de Luta*) com SFX e fallback **100% procedurais**.

---

## 1. Identidade Visual Institucional

- **Instituição:** **UnDF — Universidade do Distrito Federal**
- **Direção Visual:** Paleta institucional UnDF (`#1E5699`, `#3D8AC7`, `#8BC9EE`, grafite fosco `#0B0E14`) combinada à estética cinematográfica de menus e HUD inspirada em *Mortal Kombat X*.
- **Emblema Oficial:** `Docs/Referencias/Logo_UnDF.png`, extraído e convertido para uso em UI (`Assets/UnDFight/Art/UI/Logo_UnDF_Emblem.png`) e ícone da aplicação (`Assets/UnDFight/Art/UI/Icon_UnDFight_App.png`, `512x512`).
- **Arenas:**
  1. `Arena_Favela.unity` — **Favela Carioca ao Pôr do Sol** (Dia, Noite Limpa e Noite Chuvosa)
  2. `Arena_UnDF.unity` — **Frente da UnDF** (Campus Universitário — Brasília/DF; Dia, Noite Limpa e Noite Chuvosa)
  3. `Arena_Cadeia.unity` — **Bloco de Celas** (Penitenciária • Pavilhão de Segurança Máxima — arena do Chefe Final Inganeis)
  4. `Training.unity` — **Sala de Treino** (HUD técnica `[F1]`/`[F2]`, barra infinita e regeneração automática)

---

## 2. Elenco de 8 Lutadores (Rig Humanoid 52 Ossos @ 60 fps)

Todos os lutadores utilizam rig **Humanoid com 52 ossos** (incluindo 30 ossos de dedos), **29 clipes a 60 fps**, escala normalizada `1.0` sem *root motion* horizontal e dimensões reais calibradas via `FighterData` + `FighterScaling`:

| Lutador | Base Original (`Assets/UnDFight/Art/Source/`) | Altura | Peso | Faixa / Arquétipo | Golpe Especial / Definitivo (3 Barras) |
|---|---|---:|---:|---|---|
| **Jamal** | `Meshy_AI_Man_in_Black_*` | `1,81 m` | `95 kg` | Pesado • *Heavy Brawler* | *Martelo do Asfalto* / *COLAPSO DO ASFALTO* |
| **Tiago** | `Meshy_AI_Casual_Smiling_Man_*` | `1,78 m` | `88 kg` | Médio • *Street Scrappy* | *Sequência de Rua* + *Arremesso de Doritos* (`↓ + O`) / *ATROPELO DA RUA* |
| **Jomps** | `Meshy_AI_Shadow_Sentinel_*` | `1,65 m` | `70 kg` | Leve • *Technical Striker* | *Golpe Sombrio* (Manga) / *PRECISÃO CIRÚRGICA* |
| **Rochard** | `Meshy_AI_Vasco_Jacket_Avatar_*` | `1,77 m` | `60 kg` | Leve • *Agile Striker* | *Tornado Relâmpago* / *TEMPESTADE RELÂMPAGO* |
| **Isaac** | `Meshy_AI_Emerald_Strength_*` | `1,70 m` | `72 kg` | Leve • *Agile Striker* | *Punho Esmeralda* / *ASCENSÃO ESMERALDA* |
| **Enomoto** | `Meshy_AI_Modern_Gentleman_*` | `1,78 m` | `81 kg` | Médio • *Technical Striker* | *Estocada do Cavalheiro* (Sushi) / *DUELO DO CAVALHEIRO* |
| **Gabubu** | `Meshy_AI_Studio_Rocker_Pose_*` | `1,62 m` | `67 kg` | Leve • *Street Scrappy* | *Riff Destruidor* / *SOLO DESTRUIDOR* |
| **Inganeis** *(Chefe Final Secreto)* | `Meshy_AI_The_Watchful_Executiv_*` | `1,70 m` | `120 kg` | Pesado • *Chefe Executivo* | *Decreto de Ferro* (Maço de Dinheiro + Onda de Choque) / *DECRETO SUPREMO* |

### Animações Exclusivas de Dança de Vitória (**Adobe Mixamo** — `Assets/UnDFight/Art/Animations/Victory/`)

Cada lutador possui um clipe Humanoid em loop contínuo (com *Bake Into Pose* de rotação, Y e XZ para `applyRootMotion = false`) vinculado ao slot `"Victory"` do seu `AOC_*.overrideController`:

| Lutador | Dança de Vitória (Mixamo) | Arquivo Unity | Duração |
|---|---|---|---:|
| **Jamal** | *Macarena Dance* | `Victory_Jamal_Macarena.fbx` | `8,22 s` |
| **Tiago** | *Chicken Dance* | `Victory_Tiago_ChickenDance.fbx` | `4,75 s` |
| **Jomps** | *Dancing Maraschino Step* | `Victory_Jomps_MaraschinoStep.fbx` | `3,22 s` |
| **Rochard** | *Head Spinning* | `Victory_Rochard_HeadSpinning.fbx` | `0,83 s` |
| **Isaac** | *Snake Hip Hop Dance* | `Victory_Isaac_SnakeHipHop.fbx` | `15,25 s` |
| **Enomoto** | *Gangnam Style* | `Victory_Enomoto_GangnamStyle.fbx` | `12,35 s` |
| **Gabubu** | *Dancing* | `Victory_Gabubu_Dancing.fbx` | `12,37 s` |
| **Inganeis** | *Flair* | `Victory_Inganeis_Flair.fbx` | `1,00 s` |

---

## 3. Modelos 3D Externos de Props & Projéteis

Os ativos originais estão preservados em `Assets/UnDFight/Art/Source/Props/` e processados pelo pipeline `Tools/blender/prop_pipeline.py` (decimação limpa preservando UVs, pivô centralizado, normalização em metros e extração de texturas `URP/Lit` sem colisores físicos nos visuais de projétil):

| Prop / Projétil | Lutador Associado | Arquivo Fonte (`Assets/UnDFight/Art/Source/Props/`) | Origem / Atribuição | Prefab Unity (`Assets/UnDFight/Prefabs/Projectiles/`) |
|---|---|---|---|---|
| **Doritos (Queijo Nacho)** | Tiago (`Arremesso de Doritos`) | `Doritos/Meshy_AI_Doritos_Queijo_Nacho_Chips_20261125_texture.fbx` | Gerado via **Meshy AI** | `Prefab_Projectile_Doritos.prefab` |
| **Maço de Dinheiro** | Inganeis (`Decreto de Ferro`) | `StackOfMoney/low_poly_stack_of_money.glb` | Modelo 3D externo via **Sketchfab** | `Prefab_Projectile_StackOfMoney.prefab` |
| **Manga** | Jomps (`Golpe Sombrio`) | `Mango/mango.glb` | Modelo 3D externo via **Sketchfab** | `Prefab_Projectile_Mango.prefab` |
| **Sushi Roll** | Enomoto (`Estocada do Cavalheiro`) | `SushiRoll/sushi_roll.glb` | Modelo 3D externo via **Sketchfab** | `Prefab_Projectile_SushiRoll.prefab` |

---

## 4. Trilha Sonora Customizada e Sistema de Áudio Procedural (`44,1 kHz`)

O projeto combina uma trilha sonora principal customizada em estéreo com síntese procedural completa para SFX, *cues* e fallback automático:
- **Trilha Sonora Customizada (`Samba_de_Luta_completo.wav`):** Faixa estéreo de `77,98 s` (`44,1 kHz`, importada em `Assets/UnDFight/Art/Audio/Music/Samba_de_Luta_completo.wav` como `CompressedInMemory` / `Vorbis 0,75`, pico `-1,36 dBFS` sem clipping) catalogada por tema em `Assets/UnDFight/Resources/Audio/BgmMusicCatalog.asset` (`BgmMusicCatalog.cs`, configurado via `AudioMusicSetupEditor.cs`).
  - Preserva o *pitch* original (`1.0f`) em faixas customizadas durante o clímax de HP crítico (mantendo o aumento suave de ganho `1.12x` e escala base `0.45f`).
  - Reinicia automaticamente a partir de `0:00` a cada nova luta, próxima luta da Torre, revanche/continue/reinício de luta e retorno da luta para os menus (`restartOnMatchAndReturnToMenu = true`), preservando reprodução contínua sem cortes entre `MainMenu <-> CharacterSelect`.
- **`ProceduralAudioFactory.cs`:** Fallback automático para qualquer slot vazio do `BgmMusicCatalog` (gerando **5 temas musicais dinâmicos em loop contínuo de 8,0 s sem estalos** em `44,1 kHz`: `Menu`, `ArenaFavela`, `ArenaUnDF`, `ArenaCadeiaBoss`, `Training`), além de **100% dos SFX e *cues*** de locutor (`ROUND`, `FIGHT!`, `K.O.!`, `VICTORY`), impactos leves/pesados, bloqueios, *clash* de projéteis, ativações EX/Especial/Definitivo, quebras de cenário (madeira, plástico e vidro) e ambiente climático (chuva e vento).
- **`FightAudioManager.cs`:** Controlador persistente (`DontDestroyOnLoad`) sincronizado em tempo real com `SettingsManager` (`Master`, `Música` e `SFX`), com *crossfade* suave em tempo real entre cenas (`~0,55 s`), tema exclusivo de chefe para `Inganeis` e camada dinâmica de clímax em HP crítico.

---

## 5. Arquitetura Técnica & Ferramentas

- **Engine:** Unity `6000.5.9f1` (URP + New Input System + TextMeshPro + Cinemachine + Unity Test Framework).
- **Simulação 60 Hz Determinística:** `FixedTickClock`, `FightSimulation`, `FighterController`, `MatchManager`, `CpuAiController`.
- **Física de Cenário Híbrido v2:** `StagePhysicsLayers`, `StageInteractableManager`, `StageBreakableProp`, `StageThrowableProp`, `StageHangingProp`, `StageDynamicProp`, `StageWindController`, `StageWeatherController` (ver `Docs/FISICA_ARQUITETURA.md` e `Docs/PADRAO_CENARIOS.md`).
- **Pipeline 3D / Blender (`5.2.0`):** `Tools/blender/character_pipeline.py` (29 clipes × 8 lutadores, auditoria quadro a quadro de chão e flexão de joelhos) e `Tools/blender/prop_pipeline.py`.
- **Testes Automatizados:** `127` testes Edit Mode (`CombatSystemTests`, `WeightClassAndMovesetTests`, `StageInteractablesTests`, `MenuAndSettingsTests`, `CpuAndAudioTests`, `ArcadeTowerAndProgressionTests`, `FighterScalingTests`, `FightSimulationTests`, `UltimateSystemTests`, `ProjectilePropsAndRangedSpecialTests`, `BuildReadinessTests`) + `2` testes Play Mode (`StageThrowablePlayModeTests`).
