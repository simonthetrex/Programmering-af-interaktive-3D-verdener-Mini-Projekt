using TMPro;
using UnityEngine;

public class AmmoUI : MonoBehaviour
{
    public WeaponManager weaponManager;
    public TMP_Text ammoText;

    private void Update()
    {
        if (weaponManager == null || ammoText == null)
            return;

        Weapon weapon = weaponManager.GetCurrentWeapon();

        if (weapon == null)
            return;

        if (weapon.weaponType == Weapon.WeaponType.Knife)
        {
            ammoText.text = "∞";
        }
        else
        {
            ammoText.text = weapon.GetAmmo().ToString();
        }
    }
}