# Guia Rápido de Apresentação — UnDFight Remake

- **Executável Windows x64:** `Builds/UnDFight_Remake/UnDFightRemake.exe`
- **Versão:** `1.0.0` (`UnDF` • `1920x1080 FullScreenWindow` redimensionável)
- **Progressão / Opções salvas em JSON:** `undfight_progress.json` e `undfight_settings.json` (em `Application.persistentDataPath`)
- **Destaques Audiovisuais:** 8 lutadores com danças de vitória exclusivas do Mixamo, 4 arenas oficiais com previews completos na Seleção (incluindo `Sala de Treino`) e trilha sonora customizada (*Samba de Luta*) com reinício limpo a cada luta e no retorno ao menu.

---

## 1. Modos de Jogo (`MainMenu`)

1. **MODO TORRE (`Torre Arcade` — 7 Lutas):**
   - Enfrente **6 oponentes regulares** em sequência com dificuldade progressiva — escalonados dinamicamente por uma **Cadeia de Markov Híbrida Mascarada** (que alterna estilos/pesos, valoriza rivalidades temáticas e reserva pesos pesados e lutadores técnicos para a reta final) — pelos cenários `Favela Carioca` e `Frente da UnDF` (variando `Dia -> Noite -> Noite Chuvosa`) e o **Chefe Final Inganeis** na 7ª luta no `Bloco de Celas` (`Arena_Cadeia`).
   - Concluir a Torre Arcade pela primeira vez **desbloqueia permanentemente Inganeis** nos demais modos.
2. **VS JOGADOR (`Local Versus`):** Combate local P1 vs P2 (Teclado dividido ou Gamepad) em qualquer uma das 4 arenas.
3. **VS CPU:** Combate P1 contra a IA determinística (`Fácil`, `Médio` ou `Difícil` — alterne na Seleção com `[Tab]` ou `Y`/`Triângulo`).
4. **TREINO (`Sala de Treino` / qualquer arena):** Cronômetro infinito, regeneração automática de vida após 90 ticks sem dano e barra de energia auto-preenchida.

---

## 2. Controles Completos (Padrão)

### Navegação nos Menus & Seleção
- **Confirmar / Selecionar:** `Enter`, `J` ou `Espaço` (P1) | `Numpad Enter` ou `Numpad 4` (P2) | Botão Sul (`A`/`X` no Gamepad)
- **Voltar / Cancelar:** `Esc` ou `K` | Botão Leste (`B`/`Bola` no Gamepad)
- **Trocar Clima da Arena (`CharacterSelect`):** **`[Q]` / `[E]`** ou `LB` / `RB` (`Dia` / `Noite` / `Noite Chuvosa`)
- **Alternar Dificuldade da CPU (`CharacterSelect`):** **`[Tab]`** ou botão `Norte` (`Y`/`Triângulo`)
- **Pausa / Menu da Luta:** **`[Esc]`** ou `Start`

### Combate — Jogador 1 (P1) e Jogador 2 (P2)

| Ação | P1 (Teclado) | P2 (Teclado) | Gamepad |
|---|---|---|---|
| **Mover / Pular / Agachar** | `W A S D` | `Setas` (`↑ ← ↓ →`) | `D-Pad` ou `Analógico Esquerdo` |
| **Dash / Backdash** | `D D` ou `A A` (2 toques) | `→ →` ou `← ←` (2 toques) | `2 toques horizontais` |
| **Soco Fraco (LP)** | `J` | `Numpad 4` | `Botão Oeste (X / Quadrado)` |
| **Soco Forte (HP)** | `K` | `Numpad 5` | `Botão Norte (Y / Triângulo)` |
| **Chute Fraco (LK)** | `U` | `Numpad 1` | `Botão Sul (A / X)` |
| **Chute Forte (HK)** | `I` | `Numpad 2` | `Botão Leste (B / Bola)` |
| **Bloqueio (Stand / Crouch)** | `L` (ou `S + L`) | `Numpad 6` (ou `↓ + Numpad 6`) | `RB` ou `RT` |
| **Especial** | `O` | `Numpad 3` | `LB` ou `LT` |

> Todas as teclas de golpe/bloqueio/especial e o modo de dispositivo P1/P2 podem ser remapeados em **Opções** (`SettingsManager`).

### Comandos Avançados de Combate (3 Barras • 150 Energia Máx.)

- **Agarrão (`Throw`) / Quebra (`Throw Tech`):** `LP + LK` (`J + U` ou `Numpad 4 + Numpad 1`)
- **Rasteira (`Crouch Kick` — Low):** `↓ + HK` (`S + I` ou `↓ + Numpad 2`)
- **Voadora (`Jump Attack` — Overhead):** Qualquer ataque no ar (`LP` / `HP` / `LK` / `HK`)
- **Dial-a-Combo (Combo Strings):** Encadeie sequências rápidas de 3 golpes no acerto ou bloqueio (ex.: `LP -> LP -> HP`, `LP -> LK -> HK`, com variação `↓ + HK` no 3º golpe)
- **Arremesso de Prop do Cenário (PhysX):** **`Bloqueio + LP`** (`L + J` / `Numpad 6 + Numpad 4`) próximo ao objeto interativo da arena (quando o badge na HUD acender)
- **Golpe EX (1 Barra = `50` energia):** **`HP + Especial`** (`K + O`) ou **`HK + Especial`** (`I + O`) — versões blindadas/fortalecidas com Super Armor
- **Golpe Especial Exclusivo (2 Barras = `100` energia):** **`Especial`** (`O` / `Numpad 3` / `LB`/`LT`)
- **Golpe Especial de Projétil do Tiago (1 Barra = `50` energia):** **`Baixo + Especial`** (`S + O` — *Arremesso de Doritos* sem perder a *Sequência de Rua*)
- **Golpe Definitivo Cinematográfico (3 Barras = `150` energia):** **`Bloqueio + Especial`** (`L + O` / `Numpad 6 + Numpad 3` / `RB + LB`) — ativa Super Freeze de 20 ticks, zoom dinâmico multi-ângulo e sequência de 4 impactos determinísticos

### Atalhos do Modo Treino & Depuração

- **`[F1]`:** Liga/desliga a visualização de **Hitboxes / Hurtboxes / Pushboxes** em tempo real (e exibe/oculta a barra técnica inferior fora do Treino).
- **`[F2]`:** No Modo Treino, alterna a **IA da CPU** no P2 (`DUMMY <-> ATIVA`).
- **`[R]`:** Reinicia rapidamente o round / reseta os props quebráveis e arremessáveis no Modo Treino (fora da Torre Arcade).
