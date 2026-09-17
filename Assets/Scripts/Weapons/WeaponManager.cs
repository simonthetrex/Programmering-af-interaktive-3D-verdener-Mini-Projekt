using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [Header("Weapons")]
    public Weapon[] weapons;

    private int currentWeapon = 0;

    private void Start()
    {
        SelectWeapon(0);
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
        if (weaponIndex < 0 || weaponIndex >= weapons.Length)
            return;

        for (int i = 0; i < weapons.Length; i++)
        {
            weapons[i].gameObject.SetActive(i == weaponIndex);
        }

        currentWeapon = weaponIndex;
    }

    public Weapon GetCurrentWeapon()
    {
        return weapons[currentWeapon];
    }

    public int GetCurrentWeaponIndex()
    {
        return currentWeapon;
    }
}