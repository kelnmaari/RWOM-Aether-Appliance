[English](./README.md) | **Русский**

# RWoM: Aether Appliances (RimWorld 1.7)

[![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-blue.svg)](https://rimworldgame.com/)
[![License: BSD 3-Clause](https://img.shields.io/badge/License-BSD%203--Clause-green.svg)](./LICENSE)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2.svg)](https://discord.gg/H2KPpBn4w6)
[![Steam Workshop](https://img.shields.io/badge/Steam%20Workshop-3860258171-1b2838.svg)](https://steamcommunity.com/sharedfiles/filedetails/?id=3860258171)

Эфирные аналоги ванильных электроприборов RimWorld, а также **Эфирный генератор**, преобразующий давление эфирных труб в электричество колонии.

---

## Экосистема и репозитории

| Мод | GitHub | Steam Workshop |
| --- | --- | --- |
| **A RimWorld of Magic: Aetheric** *(Content)* | [kelnmaari/RWoM](https://github.com/kelnmaari/RWoM) | [3823345404](https://steamcommunity.com/sharedfiles/filedetails/?id=3823345404) |
| **RWoM Core: Aetheric** *(Общий API)* | [kelnmaari/RWOM-Core](https://github.com/kelnmaari/RWOM-Core) | [3833946439](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946439) |
| **RWoM Integrations: Aetheric** *(Опциональные адаптеры)* | [kelnmaari/RWOM-Integrations](https://github.com/kelnmaari/RWOM-Integrations) | [3833946677](https://steamcommunity.com/sharedfiles/filedetails/?id=3833946677) |
| **RWoM: Aether Appliances** *(Этот репозиторий)* | [kelnmaari/RWOM-Aether-Appliance](https://github.com/kelnmaari/RWOM-Aether-Appliance) | [3860258171](https://steamcommunity.com/sharedfiles/filedetails/?id=3860258171) |
| **RWoM: Aether Realms** *(Аддон)* | [kelnmaari/RWOM-Aether-Realms](https://github.com/kelnmaari/RWOM-Aether-Realms) | [3860261079](https://steamcommunity.com/sharedfiles/filedetails/?id=3860261079) |
| **RWoM: Aetheric Crystalloid** *(Аддон)* | [kelnmaari/RWOM-Aether-Crystalloid](https://github.com/kelnmaari/RWOM-Aether-Crystalloid) | [3861672419](https://steamcommunity.com/sharedfiles/filedetails/?id=3861672419) |
| **RWoM: Xenotype & Race Support** *(Аддон)* | [kelnmaari/RWOM-Race-Support](https://github.com/kelnmaari/RWOM-Race-Support) | [3861877811](https://steamcommunity.com/sharedfiles/filedetails/?id=3861877811) |

---

## Ключевые особенности

- **Иммунитет к солнечным вспышкам и ЭМИ** — питание напрямую от эфирных труб (`TorannMagic.AetherFlow.IAetherPipeConsumer`), электросеть не нужна.
- **Аккуратная вкладка `RWoM Aether`** — 6 слотов объединяют все **21 постройку** через выпадающие группы.
- **Полный паритет рецептов и связей** — автоматически отражает ванильные и модовые рецепты для кузницы, плиты, плавильни, верстаков, перегонного завода и крематория; двусторонняя связь с мультианализатором.
- **Реакция на примеси** — Чистая мана (`100%`), Анима (`+10%`, ниже расход), Дикий выброс (`+35%`, риск перегрузки), Некротическая миазма (медленнее обычно, но **`140%` скорости** на эфирном крематории), Дымка Бездны (`+15%`, утечка дымки).
- **Единый визуальный стиль** — Slate Steel & Sapphire (`#6d7682` сталь, `#5ec8ff` сапфировые трубки).
- **Вики и Codex** — интеграция со встроенной Вики Гримуара, **ICE: Codex** и **In-game wiki**.
- **9 языков** — English, Русский, 简体中文, 日本語, Español, Português, Português (Brasil), Türkçe, Українська.

### Включённые постройки (21)
- **Верстаки и наука:** кузница, плита, плавильня, верстак механика, крематорий, перегонный завод, стол изготовления, высокотехнологичный исследовательский стол, мультианализатор.
- **Освещение и маяк:** лампа, настенная лампа, прожектор, солнечная лампа, посадочный маяк *(Royalty)*.
- **Климат:** обогреватель, кондиционер.
- **Сканеры и бурение:** глубинный сканер, сканер дальнего действия, глубинный бур.
- **Мост энергии:** эфирный генератор (`2x2`, выдаёт `1200 Вт`).
- **Отдых:** сфера созерцания.

---

## Требования и порядок загрузки

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [RWoM Core: Aetheric](https://github.com/kelnmaari/RWOM-Core)
3. [A RimWorld of Magic: Aetheric](https://github.com/kelnmaari/RWoM) *(с включённым Aether Flow)*
4. **RWoM: Aether Appliances** *(этот репозиторий)*

Опционально: **Royalty**, **ICE: Codex**, **In-game wiki**.

---

## Сообщество и лицензия

- **Автор:** HUGINN (`kelnmaari`) *(создатель оригинального RWoM: TorannD)*
- **Discord:** https://discord.gg/H2KPpBn4w6
- **Issues / PR:** [github.com/kelnmaari/RWOM-Aether-Appliance](https://github.com/kelnmaari/RWOM-Aether-Appliance/issues)
- **Лицензия:** **BSD 3-Clause** — см. [`LICENSE`](./LICENSE) (Copyright © 2026 HUGINN).
