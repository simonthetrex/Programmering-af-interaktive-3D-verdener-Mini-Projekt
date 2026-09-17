using UnityEngine;

public class SimpleFPSInput : MonoBehaviour
{
    public WeaponManager weaponManager;

    private void Update()
    {
        if (weaponManager == null)
            return;

        Weapon currentWeapon = weaponManager.GetCurrentWeapon();

        if (currentWeapon == null)
            return;

        if (Input.GetMouseButton(0))
        {
            currentWeapon.Fire();
        }
    }
}