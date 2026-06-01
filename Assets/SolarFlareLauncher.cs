using UnityEngine;

public class SolarFlareLauncher : MonoBehaviour
{
    public GameObject cmePrefab;
    public Transform spawnPoint;
    public AdvancedMagnetosphere targetMagnetosphere;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) FireCME(2.5f, 10f);
        if (Input.GetKeyDown(KeyCode.Alpha2)) FireCME(5.5f, 15f);
        if (Input.GetKeyDown(KeyCode.Alpha3)) FireCME(10.0f, 25f);
    }

    public void FireCME(float pressure, float speed)
    {
        GameObject cme = Instantiate(cmePrefab, spawnPoint.position, Quaternion.identity);
        CMEBullet bullet = cme.GetComponent<CMEBullet>();
        if (bullet != null)
        {
            bullet.magnetosphere = targetMagnetosphere;
            bullet.maxPressure = pressure;
            bullet.speed = speed;
        }
    }
}