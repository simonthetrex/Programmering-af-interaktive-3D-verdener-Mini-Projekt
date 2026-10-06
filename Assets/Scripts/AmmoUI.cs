using UnityEngine;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    public WeaponManager weaponManager;
    public TMP_Text ammoText;

    private void Update()
    {
        if (weaponManager == null || ammoText == null)
            return;

        Weapon currentWeapon = weaponManager.GetCurrentWeapon();

        if (currentWeapon == null)
            return;

        if (currentWeapon.weaponType == Weapon.WeaponType.Knife)
        {
            ammoText.text = "";
            return;
        }

        ammoText.text =
            "AMMO: " +
            currentWeapon.ammo;
    }
}