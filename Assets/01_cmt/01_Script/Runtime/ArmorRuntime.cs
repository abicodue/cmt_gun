/// <summary>
/// 방어구의 런타임 가변 상태를 관리하는 Pure C# 클래스.
/// SO(불변 데이터)와 분리하여, 슬롯별로 현재 내구도만 추적한다.
/// </summary>
/// 
public class ArmorRuntime
    {
        public SO_ArmorData data { get; private set; }

        // 런타임 동적 변수
        public int currentDurability;

        public ArmorRuntime(SO_ArmorData armorData)
        {
            this.data = armorData;
            this.currentDurability = armorData.maxDurability;
        }

        /// <summary>
        /// 피격 시 방어구 내구도를 감소시킨다. 0 이하가 되면 파손 상태로 판정 가능.
        /// </summary>
        public void ReduceDurability(int amount = 1)
        {
            currentDurability = currentDurability - amount > 0 ? currentDurability - amount : 0;
        }

        public bool IsBroken => currentDurability <= 0;

        /// <summary>
        /// 이 방어구가 제공하는 현재 유효 방어력.
        /// 파손 상태일 경우 방어력 0을 반환한다.
        /// </summary>
        public int EffectiveDefense => IsBroken ? 0 : data.armorDefense;
    }
