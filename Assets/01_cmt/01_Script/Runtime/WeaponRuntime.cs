/// <summary>
/// 무기의 런타임 가변 상태를 관리하는 Pure C# 클래스.
/// SO(불변 데이터)와 분리하여 실시간 변화하는 값만 보유한다.
/// </summary>
/// 
public class WeaponRuntime
    {
        public SO_WeaponData data { get; private set; }

        // 런타임 동적 변수들
        public int currentAmmo;        // 활일 때 남은 화살 수
        public bool isBlocking;        // 방패일 때 현재 방어 자세 중인지 여부
        public int currentDurability;  // 현재 내구도

        public WeaponRuntime(SO_WeaponData weaponData)
        {
            this.data = weaponData;
            this.currentDurability = weaponData.maxDurability;

            if (weaponData.requiresAmmo)
            {
                this.currentAmmo = weaponData.maxAmmo;
            }
        }

        public void ConsumeAmmo()
        {
            if (currentAmmo > 0) currentAmmo--;
        }

        /// <summary>
        /// 무기 내구도를 감소시킨다. 0 이하가 되면 파손 상태로 판정 가능.
        /// </summary>
        public void ReduceDurability(int amount = 1)
        {
            currentDurability = currentDurability - amount > 0 ? currentDurability - amount : 0;
        }

        public bool IsBroken => currentDurability <= 0;
    }
