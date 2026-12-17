using System;
using System.Collections.Generic;
using Game.World;

namespace Game.Save
{
    /// <summary>
    /// 저장 파일 하나의 내용 (ARCHITECTURE.md 4.10). JsonUtility로 그대로 직렬화하므로 필드는
    /// public이어야 한다 — JsonUtility는 프로퍼티를 저장하지 않는다. 장비 슬롯(charge 포함),
    /// mapUnlocks는 그 기능이 생기는 단계에서 추가한다.
    /// </summary>
    [Serializable]
    public sealed class WorldSaveData
    {
        /// <summary>저장 형식이 바뀔 때마다 올린다 (ARCHITECTURE.md 4.10 "버전과 옛 저장 파일"). 2 =
        /// MVP 4·5단계에서 늘어난 stats·statusEffects·durability·hubStructures. 3 = InventorySlotData.
        /// slotIndex 추가(가방·보관함을 정확히 같은 칸에 복원). 4 = deathBag(MVP 6단계, mapId가 비어
        /// 있으면 "주머니 없음"). 5 = loreNoteIds(MVP 7단계 쪽지 기록, 없으면 빈 목록). 6 = weatherId·weatherEndsAtMinute·rainMinutesTotal(MVP 8단계, 없으면 새로 뽑음). 7 = 그리드 인벤토리
        /// (inventorySlots → inventory: 그리드 위치·회전, 장착한 가방과 내용물, 단축칸, 신선도 묶음; 사망 주머니도
        /// 묶음 목록으로). 옛 버전 파일을 불러올 때 새로 생긴 필드는 JsonUtility가 C# 기본값(필드 초기값, 예:
        /// deathBag.mapId "")으로 채운다. 단 MinSupportedVersion보다 옛 파일은 버린다(SaveService.Load).</summary>
        public const int CurrentVersion = 7;

        /// <summary>이보다 옛 저장 파일은 불러오지 않는다 — 7에서 소지품 구조가 통째로 바뀌어 기본값으로 채울 수
        /// 없다(docs/design/GAME_DESIGN.md 7장, 그리드 인벤토리 도입 때 옛 저장은 버리기로 함).</summary>
        public const int MinSupportedVersion = 7;

        public int version = CurrentVersion;
        public WorldSettings settings;
        public long clockTotalMinutes;
        public string currentMapId = "";
        public float playerX;
        public float playerY;
        public PlayerInventorySaveData inventory = new PlayerInventorySaveData();
        public List<MapSaveData> maps = new List<MapSaveData>();
        public List<StatSaveData> stats = new List<StatSaveData>();
        public List<StatusEffectSaveData> statusEffects = new List<StatusEffectSaveData>();
        public List<StructureSaveData> hubStructures = new List<StructureSaveData>();
        public DeathBagRecord deathBag = new DeathBagRecord();
        public List<string> loreNoteIds = new List<string>();
        public string weatherId = "";
        public long weatherEndsAtMinute;
        public long rainMinutesTotal;
    }

    /// <summary>옛 슬롯 방식 칸 하나. 지금은 설치한 보관함의 내용물 JSON에만 쓴다(그리드 인벤토리 6단계에서
    /// 보관함도 그리드로 바꾸면 지운다).</summary>
    [Serializable]
    public sealed class InventorySlotData
    {
        public string itemId;
        public int count;
        public long spoilAtMinute;
        public int durability = -1;

        /// <summary>어느 칸이었는지(가방·보관함 모두 공용). -1 = 모른다(버전 3 이전 저장 파일) — 그러면
        /// 빈 칸부터 채우는 옛 방식으로 되돌린다.</summary>
        public int slotIndex = -1;
    }

    /// <summary>은신처에 설치된 구조물 하나 (ARCHITECTURE.md 4.5, add-structure 스킬 5절). PersistentId가
    /// 아니라 셀 좌표 + 정의 id로 저장한다 — 설치·철거로 런타임에 생기고 없어지는 오브젝트라서다.
    /// untilMinute·extra의 뜻은 구조물 종류마다 다르다(화로: 연료가 다 타는 시각, 보관함: 내용물 JSON).</summary>
    [Serializable]
    public sealed class StructureSaveData
    {
        public string definitionId;
        public int cellX;
        public int cellY;
        public int state;
        public long untilMinute;
        public string extra;
    }

    [Serializable]
    public sealed class StatSaveData
    {
        public string id;
        public float value;
    }

    [Serializable]
    public sealed class StatusEffectSaveData
    {
        public string id;
        public long untilMinute;
    }

    [Serializable]
    public sealed class MapSaveData
    {
        public string mapId;
        public long lastVisitedMinute;
        public List<ObjectSaveData> objects = new List<ObjectSaveData>();
    }

    [Serializable]
    public sealed class ObjectSaveData
    {
        public string persistentId;
        public int state;
        public long untilMinute;
        public string extra;
    }
}
