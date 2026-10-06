using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [Header("Weapons")]
    public Weapon[] weapons;

    private int currentWeapon = 0;

    private void Start()
    {
        if (weapons != null && weapons.Length > 0)
        {
            SelectWeapon(0);
        }
    }

    private void Update()
    {
        HandleWeaponSwitching();
    }

    private void HandleWeaponSwitching()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SelectWeapon(0);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SelectWeapon(1);
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SelectWeapon(2);
        }

        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            SelectWeapon(3);
        }
    }

    public void SelectWeapon(int weaponIndex)
    {
        if (weapons == null || weaponIndex < 0 || weaponIndex >= weapons.Length)
            return;

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].gameObject.SetActive(i == weaponIndex);
            }
        }

        currentWeapon = weaponIndex;
    }

    public Weapon GetCurrentWeapon()
    {
        if (weapons == null || currentWeapon < 0 || currentWeapon >= weapons.Length)
            return null;

        return weapons[currentWeapon];
    }

    public int GetCurrentWeaponIndex()
    {
        return currentWeapon;
    }

    public Weapon GetWeapon(Weapon.WeaponType type)
    {
        if (weapons == null)
            return null;

        foreach (Weapon weapon in weapons)
        {
            if (weapon != null && weapon.weaponType == type)
            {
                return weapon;
            }
        }

        return null;
    }
}