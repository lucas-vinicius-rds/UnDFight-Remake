# UnDFight Remake

Jogo de luta **2.5D** desenvolvido em **Unity 6 (`6000.5.9f1`)** com **Universal Render Pipeline (URP)**, simulação de combate determinística a **60 Hz** (`1 tick = 16,667 ms`, plano XY em `Z = 0`), sistema de física híbrido para objetos interativos nos cenários, 8 lutadores jogáveis, 4 arenas com variação climática, Modo Torre Arcade e trilha sonora customizada.

> **Jogar / Baixar no itch.io:** **[https://jamal-balanga.itch.io/undfight](https://jamal-balanga.itch.io/undfight)**

---

## Como Baixar e Jogar (Windows)

1. Acesse a página oficial no **[itch.io](https://jamal-balanga.itch.io/undfight)** e baixe o arquivo `.zip` da build Windows.
2. **Extraia todo o conteúdo** do `.zip` para uma pasta no seu computador *(não execute o `.exe` direto de dentro do `.zip`)*.
3. Abra o arquivo **`UnDFightRemake.exe`**.
4. Caso apareça o aviso do Windows Defender SmartScreen (*"O Windows protegeu o computador"*), clique em **"Mais informações"** -> **"Executar mesmo assim"**.

> **Dica:** O chefe final **Inganeis** começa bloqueado e é desbloqueado permanentemente ao concluir as 7 lutas do **Modo Torre**.

---

## Modos de Jogo

- **Modo Torre (`Torre Arcade` — 7 Lutas):** Enfrente 6 oponentes em sequência escolhidos dinamicamente por uma Cadeia de Markov Híbrida (que alterna estilos, pesos e rivalidades) pelas arenas *Favela Carioca* e *Frente da UnDF* (ciclando climas *Dia -> Noite -> Noite Chuvosa*), culminando na batalha final contra **Inganeis** no *Bloco de Celas*.
- **VS Jogador (`Local Versus`):** Partidas locais P1 vs P2 (teclado dividido ou gamepads) em qualquer uma das 4 arenas.
- **VS CPU:** Combate P1 contra IA determinística com 3 níveis de dificuldade (`Fácil`, `Médio` e `Difícil`).
- **Treino (`Sala de Treino` / qualquer arena):** Tempo infinito, regeneração automática de vida, barra de energia auto-preenchida e visualização em tempo real de *hitboxes/hurtboxes/pushboxes*.

---

## Elenco de Lutadores (8 Personagens)

Todos os personagens possuem rig Humanoid de 52 ossos, animações a 60 fps, atributos balanceados por faixa de peso/altura e danças exclusivas de vitória:

| Lutador | Altura | Peso | Arquétipo | Golpe Especial / Definitivo (3 Barras) |
|---|---:|---:|---|---|
| **Jamal** | `1,81 m` | `95 kg` | Pesado • *Heavy Brawler* | *Martelo do Asfalto* / *COLAPSO DO ASFALTO* |
| **Tiago** | `1,78 m` | `88 kg` | Médio • *Street Scrappy* | *Sequência de Rua* + *Arremesso de Doritos* (`↓ + O`) / *ATROPELO DA RUA* |
| **Jomps** | `1,65 m` | `70 kg` | Leve • *Technical Striker* | *Golpe Sombrio* (Manga) / *PRECISÃO CIRÚRGICA* |
| **Rochard** | `1,77 m` | `60 kg` | Leve • *Agile Striker* | *Tornado Relâmpago* / *TEMPESTADE RELÂMPAGO* |
| **Isaac** | `1,70 m` | `72 kg` | Leve • *Agile Striker* | *Punho Esmeralda* / *ASCENSÃO ESMERALDA* |
| **Enomoto** | `1,78 m` | `81 kg` | Médio • *Technical Striker* | *Estocada do Cavalheiro* (Sushi) / *DUELO DO CAVALHEIRO* |
| **Gabubu** | `1,62 m` | `67 kg` | Leve • *Street Scrappy* | *Riff Destruidor* / *SOLO DESTRUIDOR* |
| **Inganeis** *(Chefe Secreto)* | `1,70 m` | `120 kg` | Pesado • *Chefe Executivo* | *Decreto de Ferro* (Maço de Dinheiro + Onda de Choque) / *DECRETO SUPREMO* |

---

## Arenas Oficiais

| Arena | Cena Unity | Climas / Destaques |
|---|---|---|
| **Favela Carioca** | `Assets/UnDFight/Scenes/Arena_Favela.unity` | Pôr do Sol (`Dia`), `Noite`, `Noite Chuvosa`, `Noite de Neve` • Objetos quebráveis e arremessáveis |
| **Frente da UnDF** | `Assets/UnDFight/Scenes/Arena_UnDF.unity` | `Dia`, `Noite`, `Noite Chuvosa`, `Noite de Neve` • Barreiras, cavaletes e lixeiras interativas |
| **Bloco de Celas** | `Assets/UnDFight/Scenes/Arena_Cadeia.unity` | Pavilhão penitenciário • Arena do Chefe Final **Inganeis** |
| **Sala de Treino** | `Assets/UnDFight/Scenes/Training.unity` | Arena tática para prática de combos e inspeção de *hitboxes* |

---

## Atualização de Natal

- **Gorros de Natal nos 8 Lutadores:** Acoplados ao esqueleto *Humanoid* em combate, na seleção de personagens e em todas as danças de vitória sem afetar o determinismo de 60 Hz ou *hitboxes*.
- **Novo Clima `Noite de Neve`:** Disponível em *Favela Carioca* e *Frente da UnDF* (`Q / E` na seleção de mapas ou `F6` no Treino), com neve 3D com colisão física, superfícies nevadas, acúmulo de neve nos cenários e áudio procedural de brisa invernal.
- **Decoração Temática e Presentes Arremessáveis:** Árvores de Natal, cordões animados de pisca-pisca e 2 presentes arremessáveis extras por arena (que quebram em fragmentos coloridos com o prompt `PRESENTE!`), além de nevasca leve nos menus.
- **Tema Configurável nas Opções:** Em **Opções -> Tema Natalino**, é possível alternar em tempo real entre `ATIVADO`, `DESATIVADO` *(visual clássico)* ou `AUTO (DEZ)`.

---

## Controles

### Menus e Seleção
- **Confirmar / Selecionar:** `Enter`, `J` ou `Espaço` (P1) | `Numpad Enter` ou `Numpad 4` (P2) | Botão Sul (`A` / `X` no Gamepad)
- **Voltar / Cancelar:** `Esc` ou `K` | Botão Leste (`B` / `Bola` no Gamepad)
- **Alternar Clima da Arena:** `Q` / `E` ou `LB` / `RB`
- **Alternar Dificuldade da CPU:** `Tab` ou Botão Norte (`Y` / `Triângulo`)
- **Pausar Luta:** `Esc` ou `Start`

### Combate (Teclado e Gamepad)

| Ação | Jogador 1 (Teclado) | Jogador 2 (Teclado) | Gamepad |
|---|---|---|---|
| **Mover / Pular / Agachar** | `W A S D` | `Setas` (`↑ ← ↓ →`) | `D-Pad` ou `Analógico Esquerdo` |
| **Dash / Backdash** | `D D` ou `A A` | `→ →` ou `← ←` | `2 toques horizontais` |
| **Soco Fraco (LP)** | `J` | `Numpad 4` | `Botão Oeste (X / Quadrado)` |
| **Soco Forte (HP)** | `K` | `Numpad 5` | `Botão Norte (Y / Triângulo)` |
| **Chute Fraco (LK)** | `U` | `Numpad 1` | `Botão Sul (A / X)` |
| **Chute Forte (HK)** | `I` | `Numpad 2` | `Botão Leste (B / Bola)` |
| **Bloqueio (Em pé / Agachado)** | `L` (ou `S + L`) | `Numpad 6` (ou `↓ + Numpad 6`) | `RB` ou `RT` |
| **Especial** | `O` | `Numpad 3` | `LB` ou `LT` |

### Comandos Especiais & Atalhos
- **Agarrão (`Throw`) / Quebra (`Throw Tech`):** `LP + LK` (`J + U` ou `Numpad 4 + Numpad 1`)
- **Rasteira (`Low`):** `↓ + HK` (`S + I` ou `↓ + Numpad 2`)
- **Voadora (`Overhead`):** Qualquer ataque no ar
- **Arremessar Prop do Cenário:** `Bloqueio + LP` (`L + J` ou `Numpad 6 + Numpad 4`) perto de um objeto interativo
- **Golpe EX (1 Barra):** `HP + Especial` (`K + O`) ou `HK + Especial` (`I + O`)
- **Golpe Especial (2 Barras):** `Especial` (`O` / `Numpad 3`)
- **Projétil do Tiago (1 Barra):** `↓ + Especial` (`S + O`)
- **Golpe Definitivo Cinematográfico (3 Barras):** `Bloqueio + Especial` (`L + O` ou `Numpad 6 + Numpad 3`)
- **Modo Treino:** `F1` (exibir *hitboxes/hurtboxes*), `F2` (ligar/desligar IA no P2), `R` (resetar round e cenário)

> Os controles de teclado e gamepad também podem ser remapeados dentro do menu **Opções**.

---

## Estrutura e Como Abrir no Unity

- **Engine:** Unity `6000.5.9f1` (URP, New Input System, TextMeshPro, Cinemachine, Unity Test Framework)
- **Cena Inicial:** `Assets/UnDFight/Scenes/MainMenu.unity`
- **Scripts Principais:** `Assets/UnDFight/Scripts/` (`Core`, `Fighters`, `AI`, `Audio`, `Camera`, `StagePhysics`, `UI`, `Editor`)
- **Pipeline 3D (Blender):** `Tools/blender/character_pipeline.py`, `Tools/blender/prop_pipeline.py` e `Tools/blender/christmas_assets_generator.py`
- **Testes Automatizados:** `138` testes **Edit Mode** (14 suítes em `Assets/UnDFight/Scripts/Tests/EditMode/`) e `2` testes **Play Mode** (`Assets/UnDFight/Scripts/Tests/PlayMode/StageThrowablePlayModeTests.cs`)

### Documentação Adicional

- [Guia Rápido de Apresentação](Docs/GUIA_APRESENTACAO.md)
- [Arquitetura da Física de Cenário](Docs/FISICA_ARQUITETURA.md)
- [Padrão de Cenários](Docs/PADRAO_CENARIOS.md)
- [Créditos e Atribuições](Docs/CREDITOS.md)
- [Progresso do Projeto](Docs/PROGRESSO.md) e [Changelog](Docs/CHANGELOG.md)
- Frame Data por Lutador: [Jamal](Docs/FrameData_Jamal.md) • [Tiago](Docs/FrameData_Tiago.md) • [Jomps](Docs/FrameData_Jomps.md) • [Rochard](Docs/FrameData_Rochard.md) • [Isaac](Docs/FrameData_Isaac.md) • [Enomoto](Docs/FrameData_Enomoto.md) • [Gabubu](Docs/FrameData_Gabubu.md) • [Inganeis](Docs/FrameData_Inganeis.md)
