---
name: add-item
description: 새 아이템(재료, 도구, 무기, 음식, 가방)이나 제작 레시피·루팅 테이블을 추가·수정하거나, 아이템의 그리드 칸 크기를 정할 때 사용한다. 드롭 테이블이나 레시피가 아직 없는 아이템 id를 참조할 때도 먼저 이 스킬로 아이템을 만든다.
---

# 아이템·레시피 추가

## 1. ItemDefinition
`Assets/_Project/Data/Items/<id>.asset`
- `id`: 소문자 스네이크 (`wood_log`, `stone_axe`, `cooked_meat`). **저장 파일이 이 값을 쓰므로 한 번 정하면 바꾸지 않는다.** 이름을 바꾸고 싶으면 `displayName`만 바꾼다.
- `displayName`, `description`(가방 화면 정보 창에 그대로 보인다 — 비워 두지 않는다), `icon` (Art/Items, 128×128, Center 피벗)
- `maxStackSize`: 재료 99, 도구·무기 1, 음식 20 기본. 내구도가 있는 아이템은 값과 상관없이 겹치지 않는다.
- `weight`: 개당 무게 (소지품 무게 한도와 비교)
- `gridWidth` × `gridHeight`: 그리드에서 차지하는 칸 수(가로×세로, 기본 1×1). 회전하면 가로·세로가 바뀐다. 크기는 기획(`docs/design/GAME_DESIGN.md` 7장 그리드 인벤토리)의 예를 기준으로 사용자에게 확인한다. **주머니 그리드보다 큰 아이템은 가방 없이는 들 수 없으니** 주머니 크기(`Data/Player/PlayerInventorySettings`)와 비교해 본다.
- `category`: `ItemCategory` 열거형(Material, Tool, MeleeWeapon, Firearm, Ammo, Food, Water, Medicine, Clothing, Light, Fuel, Key, Seed, Bag 등)
- 선택 데이터 (해당하는 것만 채운다)
  - `tool`: 종류(Axe, Pickaxe, Hammer...), 등급(int), 채집 데미지
  - `weapon`: 데미지, 공격 간격, 사거리
  - `consumable`: 스탯 id → 회복량 목록 (`SurvivalStatDefinition.id` 사용)
  - `bag`(`isBag`, 카테고리 `Bag`): 장착했을 때 생기는 가방 그리드 크기(`gridWidth`×`gridHeight`)와 무게 한도 보너스. 가방은 겹치지 않는다. 주머니·가방 안에는 빈 가방만 들어가고, 물건이 든 가방은 장비 칸·땅·보관함에만 둘 수 있다.

새 선택 데이터 종류가 필요하면 `ItemDefinition`에 필드를 늘리기 전에 사용자와 상의한다.

## 2. 아이템 등록
- 모든 `ItemDefinition`은 `ItemDatabase` 에셋 하나에 등록한다 (id → 정의 조회, 저장 불러오기에 필요).
- 등록 누락을 막기 위해 `ItemDatabase`에는 에디터에서 `Data/Items` 폴더를 자동 수집하는 버튼(`Refresh`)을 둔다. 새 아이템을 만든 뒤 사용자에게 눌러 달라고 체크리스트에 적는다.
- id 중복은 `ItemDatabase.OnValidate`에서 경고한다.

## 3. 레시피
`Assets/_Project/Data/Recipes/<결과id>.asset` — `RecipeDefinition`
- `ingredients`: 아이템 id + 수량
- `result`: 아이템 id + 수량
- `station`: 필요한 작업대 종류 (None = 손 제작)
- `unlock`: 처음부터 / 아이템 획득 시 / 기타 (사용자에게 확인)

## 4. 그리드 인벤토리와 맞추기
- 아이템 상태는 `ItemStack`(`Inventory/`)이다. 새로 얻는 아이템은 `ItemStackFactory.CreateFresh`(부패 시각·최대 내구도 적용)나 `PlayerInventory.Collect`로 만든다. `new ItemStack(...)`을 여기저기서 직접 만들지 않는다.
- 소지품에 넣을 때는 `PlayerInventory.Collect`/`CollectStack`(자동 배치: 겹치기 → 가방 → 주머니 → 발밑)을 쓴다. 그리드를 직접 고치지 않는다.
- 캐비닛·묻힌 상자의 내용물은 `LootTableDefinition`(`Data/Loot/`)에 둔다. 캐비닛으로 열리는 테이블은 `containerGridSize`(0이면 내용물에 맞춰 자동)를 정하고, 내용물이 그 그리드에 다 들어가는지 확인한다.
- 정의를 바꿔 칸 크기·가방 크기가 줄면 저장된 배치가 안 맞을 수 있다(복원 때 안 들어가는 물건은 자동 배치되거나 발밑에 떨어진다). 이미 쓰는 아이템의 크기를 바꿀 때는 사용자에게 알린다.

## 5. 떨어진 아이템
- 월드에 떨어지는 아이템은 공용 `Pickup` 프리팹 하나를 `ObjectPool`로 재사용한다. 아이템마다 프리팹을 만들지 않는다.
- `Pickup`: Sorting `Entities`, 물리 `Pickup`, Rigidbody2D(작은 튕김) + 트리거 흡수 범위.

## 6. 균형 수치를 정할 때
수치는 임의로 정하지 말고 근거를 남긴다. 예: "도끼 1등급 채집 데미지 3, 참나무 HP 9 → 3번에 채집". 사용자에게 표로 보여 주고 확인받는다.
