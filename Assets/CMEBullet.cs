using UnityEngine;
using System.Collections;

public class CMEBullet : MonoBehaviour
{
    public float speed = 15f;
    public AdvancedMagnetosphere magnetosphere;
    public float maxPressure = 9.5f;
    
    private ParticleSystem pSystem;
    private bool hasHit = false;

    void Start()
    {
        if (magnetosphere != null)
        {
            transform.LookAt(magnetosphere.transform.position);
        }
        pSystem = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        if (magnetosphere != null && !hasHit)
        {
            transform.position = Vector3.MoveTowards(transform.position, magnetosphere.transform.position, speed * Time.deltaTime);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name == "EarthSystem" && !hasHit)
        {
            if (Vector3.Distance(transform.position, other.transform.position) < 15f)
            {
                hasHit = true;
                if(pSystem != null) pSystem.Stop(); 
                StartCoroutine(HandleStorm());
            }
        }
    }

    IEnumerator HandleStorm()
    {
        float t = 0;
        while (t < 2f)
        {
            magnetosphere.solarWindPressure = Mathf.Lerp(0, maxPressure, t / 2f);
            t += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(3f);

        t = 0;
        while (t < 4f)
        {
            magnetosphere.solarWindPressure = Mathf.Lerp(maxPressure, 0, t / 4f);
            t += Time.deltaTime;
            yield return null;
        }
        Destroy(gameObject);
    }
}