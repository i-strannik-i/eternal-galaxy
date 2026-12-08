# ETERNAL GALAXY — карта документации

**Назначение:** единая точка входа для разработчика и Codex. Сначала открой этот индекс, затем только документы нужной подсистемы.

## Порядок чтения для любой задачи

1. [AGENTS.md](../AGENTS.md) — обязательные правила для Codex.
2. [Текущий статус](STATUS.md) — что реально реализовано и проверено.
3. [Журнал решений](../DECISIONS.md) — что пользователь утвердил.
4. [Обзор проекта](01_PRODUCT/PROJECT_OVERVIEW.md) — общая концепция.
5. [Дорожная карта](01_PRODUCT/ROADMAP.md) — очередность работ.
6. Документ конкретной подсистемы из разделов ниже.

## Структура

```text
/
├── AGENTS.md
├── README.md
├── DECISIONS.md
├── CONTRIBUTING.md
├── docs/
│   ├── INDEX.md
│   ├── STATUS.md
│   ├── 01_PRODUCT/
│   ├── 02_GAMEPLAY/
│   ├── 03_WORLD/
│   ├── 04_TECHNICAL/
│   ├── 05_TESTING/
│   └── 90_ARCHIVE/
├── Assets/
├── Server/
└── scripts/
```

## 01 — Product

- [Обзор ETERNAL GALAXY](01_PRODUCT/PROJECT_OVERVIEW.md).
- [Roadmap](01_PRODUCT/ROADMAP.md).

## 02 — Gameplay

- [Вход и персонажи](02_GAMEPLAY/ACCOUNT_ENTRY.md).
- [Старт на планете](02_GAMEPLAY/PLANET_START.md).
- [Корпоративная система 1.0](02_GAMEPLAY/CORPORATE_SYSTEM.md) — регистрация организаций, собственность, должности и права, корпоративные финансы, имущество, персонал, смена руководства, устав и преемственность.

## 03 — World

### Галактика и система Гелиос
- [Паспорт системы Гелиос](03_WORLD/HELIOS_SYSTEM.md).

### Новая Эдем
- [Альфа-правила и экономика](03_WORLD/NEW_EDEN/ALPHA_RULES.md).
- [География](03_WORLD/NEW_EDEN/GEOGRAPHY.md).
- [Атлас](03_WORLD/NEW_EDEN/ATLAS.md).
- [Аудит готовности планеты 0.1](03_WORLD/NEW_EDEN/PLANET_READINESS_AUDIT.md).
- [Биомы, флора и фауна](03_WORLD/NEW_EDEN/BIOMES.md).
- [Каталог видов](03_WORLD/NEW_EDEN/SPECIES_CATALOG.md).
- [Поселения и инфраструктура](03_WORLD/NEW_EDEN/SETTLEMENTS_INFRASTRUCTURE.md).

### NPC, экономика и социальные системы
- [Стартовый состав NPC](03_WORLD/NEW_EDEN/NPC/STARTING_ROSTER.md).
- [Цивилизация и экономика NPC](03_WORLD/NEW_EDEN/NPC/CIVILIZATION_ECONOMY.md).
- [Экономическая симуляция NPC](03_WORLD/NEW_EDEN/NPC/ECONOMY_SIMULATION.md).
- [Социальная жизнь NPC](03_WORLD/NEW_EDEN/NPC/SOCIAL_LIFE.md).
- [Репутация](03_WORLD/SOCIAL/REPUTATION_SYSTEM.md).

### Визуальное направление
- [Визуальная библия Новой Эдем](03_WORLD/NEW_EDEN/VISUAL/VISUAL_BIBLE.md).
- [Visual Development 1.0](03_WORLD/NEW_EDEN/VISUAL/VISUAL_DEVELOPMENT.md).

## 04 — Technical

- [Unity visual audit](04_TECHNICAL/UNITY_VISUAL_AUDIT.md).
- Технические архитектурные спецификации добавлять сюда по подсистемам.

## 05 — Testing

- [Тест альфы](05_TESTING/ALPHA_TEST.md).

## 90 — Archive

Сюда помещаются только заменённые материалы с отметкой DEPRECATED, датой и ссылкой на актуальную замену.

## Как выбрать источник

| Вопрос | Канонический источник |
|---|---|
| Что пользователь утвердил? | `DECISIONS.md` |
| Что сейчас действительно работает? | `STATUS.md`, `ROADMAP.md`, код и результаты проверок |
| Какой продукт строим? | `PROJECT_OVERVIEW.md` |
| Как работает альфа-вход? | `ACCOUNT_ENTRY.md` |
| Как устроен стартовый район? | `PLANET_START.md` и `NEW_EDEN/ALPHA_RULES.md` |
| Как устроены компании и корпоративное управление? | `02_GAMEPLAY/CORPORATE_SYSTEM.md` |
| Какая планета должна быть визуально? | `VISUAL_BIBLE.md` |
| Как устроена экономика NPC? | `ECONOMY_SIMULATION.md` |

## Правила актуальности

- Не создавай новый документ, если нужная тема уже имеет канонический файл.
- Перед изменением сверяйся с журналом решений и статусом.
- Если документ устарел — обнови его на месте; заменённый документ пометь DEPRECATED.
- После переноса документов проверь все относительные ссылки.
- Не считай спецификации мира подтверждением реализации в Unity или на сервере.
