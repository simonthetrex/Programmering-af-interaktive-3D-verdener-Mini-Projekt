using UnityEngine;

public class SimpleFPSInput : MonoBehaviour
{
    public WeaponManager weaponManager;

    private void Update()
    {
        // Don't shoot while paused, or while the game is frozen
        // (pause menu, T-Rex visual novel, etc.). Without this, clicking a
        // menu button or advancing the dialogue would also fire the weapon.
        if (PauseMenu.IsPaused || Time.timeScale <= 0f)
            return;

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