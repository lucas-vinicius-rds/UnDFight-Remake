# Frame Data — Tiago (`street_scrappy`)

- **Altura:** `1,78 m` | **Peso:** `88 kg` | **Faixa de Peso:** `Médio (75–90 kg)` | **Arquétipo:** `Street Scrappy`
- **Taxa de Quadros:** **`60 fps`** (`1 frame = 1 tick de simulação = 16,667 ms`)
- **Rig:** Humanoid (`Tiago_Armature`, `52` ossos, escala `1.0`, sem *root motion*)
- **FBX:** `Assets/UnDFight/Art/Models/Tiago/Tiago.fbx`

---

## Golpes (Ataques)

| Golpe | Startup (frames) | Active (frames) | Recovery (frames) | Total (frames) | Duração (s) | Janela Ativa (frames 1-based) | Notas |
|---|---:|---:|---:|---:|---:|---|---|
| **LightPunch** | 6 | 3 | 11 | 20 | 0,333 s | 7–9 | Soco reto apressado e meio torto sem alinhamento perfeito de ombro (`LeftHand`) |
| **HeavyPunch** | 10 | 4 | 19 | 33 | 0,550 s | 11–14 | Mata-cobra aberto e largo inclinando o tronco junto com o golpe (`RightHand`) |
| **LightKick** | 7 | 4 | 13 | 24 | 0,400 s | 8–11 | Bico/chute baixo improvisado de rua (`LeftFoot`) |
| **HeavyKick** | 12 | 5 | 22 | 39 | 0,650 s | 13–17 | Chute alto desengonçado erguendo o braço oposto para equilíbrio (`LeftFoot`) |
| **ComboPunchFinisher** | 9 | 4 | 18 | 31 | 0,517 s | 10–13 | Finalizador de mão de combo string: cotovelada/cruzado giratório agressivo de rua (`RightHand`) |
| **ComboKickFinisher** | 11 | 4 | 20 | 35 | 0,583 s | 12–15 | Finalizador de chute de combo string: chute giratório baixo/médio estiloso de rua (`LeftFoot`) |
| **CrouchKick** | 10 | 4 | 19 | 33 | 0,550 s | 11–14 | Rasteira agachada baixa varrendo o chão com a perna estendida à frente (`LeftFoot`, `HitHeight.Low`, derruba) |
| **JumpAttack** | 5 | 9 | 7 | 21 | 0,350 s | 6–14 | Voadora aérea descendente em diagonal (`LeftFoot`, `HitHeight.Overhead`, quebra guarda agachada) |
| **Throw** | 6 | 3 | 16 | 25 | 0,417 s | 7–9 | Agarrão de curto alcance com ambas as mãos (`relaxed_grip`) seguido de arremesso firme de ombro/tronco (`Unblockable`) |
| **Special** | 10 | 5 | 18 | 33 | 0,550 s | 11–15 | Especial **Sequência de Rua**: cruzado apressado de esquerda emendando em mata-cobra descendente brutal (`LeftHand`+`RightHand`) |
| **RangedSpecial** | 9 | 4 | 12 | 25 | 0,417 s | 10–13 | **Arremesso de Doritos** (`Baixo + Especial`, 1 barra / `50` energia): dispara prop 3D giratório em 60 Hz (`8,8 m/s`, `105` dano / `16` chip, `HitHeight.Mid`, máx. 1 projétil ativo, *Projectile Clash*) |

---

## Movimentação, Defesa e Estados

| Clipe | Frames | Duração (60 fps) | Loop | Root Motion | Observações |
|---|---:|---:|:---:|:---:|---|
| **Idle** | 60 (1–61) | 1,000 s | Sim | Não | Base aberta e assimétrica, guarda mais baixa e solta, leve ginga irregular de rua |
| **WalkForward** | 48 (1–49) | 0,800 s | Sim | Não | Passada solta e menos cadenciada, braços balançando fora da guarda padrão (avanço) |
| **WalkBackward** | 48 (1–49) | 0,800 s | Sim | Não | Passada solta e menos cadenciada, braços balançando fora da guarda padrão (recuo) |
| **CrouchWalkForward** | 48 (1–49) | 0,800 s | Sim | Não | Deslocamento tático agachado para frente mantendo guarda baixa e altura de hurtbox reduzida |
| **CrouchWalkBackward** | 48 (1–49) | 0,800 s | Sim | Não | Recuo tático agachado mantendo guarda baixa fechada e altura de hurtbox reduzida |
| **DashForward** | 14 (1–15) | 0,233 s | Não | Não | Impulso explosivo para frente com inclinação de tronco, guarda firme e retorno ao `Idle` (cancelável após tick 8) |
| **DashBackward** | 16 (1–17) | 0,267 s | Não | Não | Recuo elástico rápido afastando tronco/cabeça para trás e amortecendo na base (evasão nos 5 primeiros ticks) |
| **Jump** | 48 (1–49) | 0,800 s | Não | Não | Arco aéreo puro (`0.0` decolagem → `0.50` ápice → `1.0` contato no solo) sincronizado com `JumpProgress` |
| **Crouch** | 30 (1–31) | 0,500 s | Não | Não | Agachamento em guarda baixa mantido até o frame 31 enquanto segurado |
| **BlockStand** | 24 (1–25) | 0,400 s | Não | Não | Encolhe os ombros e cruza os antebraços em frente ao rosto de forma instintiva até o último frame |
| **BlockCrouch** | 24 (1–25) | 0,400 s | Não | Não | Guarda baixa agachada protegendo rosto e costelas com absorção de impacto e sustentação firme até o último frame |
| **RangedThrow** | 25 (1–26) | 0,417 s | Não | Não | Arremesso atlético de 1 braço (`RightHand`, `9/4/12`) com chicote de quadril/ombro, soltura no frame 10 (`relaxed_grip`) e retorno limpo ao `Idle` |
| **HitReact** | 20 (1–21) | 0,333 s | Não | Não | Recuo rápido de tronco e cabeça com contra-rotação de ombros ao sofrer golpe leve/médio, recuperando para `Idle` |
| **HitReactHeavy** | 26 (1–27) | 0,433 s | Não | Não | Reação pesada de impacto (whip forte de cabeça/peito, absorção no joelho dianteiro e contra-balanço firme de recuperação) |
| **KnockDown** | 45 (1–46) | 0,750 s | Não | Não | Queda pesada em cadeia (quadril -> costas -> atraso de cabeça/braços -> quique e repouso relaxado no chão) |
| **GetUp** | 40 (1–41) | 0,667 s | Não | Não | Levantamento a partir do chão até `Idle` |
| **Victory** | 60 (1–61) | 1,000 s | Não | Não | Comemoração descontraída de rua erguendo o braço e mantendo a pose até o último frame |
| **Defeat** | 50 (1–51) | 0,833 s | Não | Não | Queda contínua para frente/lado: joelhos -> apoio breve de mão -> colapso de bruços/lado no chão sem inversão |
| **Turn180** | 8 (1–9) | 0,133 s | Não | Não | Pivô de troca de lado em pé: flexão leve nos joelhos, giro de tronco/cabeça, passo curto e retorno ao `Idle` |
