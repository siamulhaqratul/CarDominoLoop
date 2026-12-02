using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ExampleBox : ExampleGameBehaviour
{
    // Update is called once per frame
    void Update()
    {
        if (!currentGameState.Equals(RTGameState.PLAYING)) return;

        if (Input.GetMouseButtonDown(1))
        {
            exampleGameManager.DestroyBox(this);
        }
    }

    public override void OnBoxDestroy(ExampleBox box)
    {
        base.OnBoxDestroy(box);

        if (!box.Equals(this)) return;

        rtTools.poolManager.Destroy(gameObject);
    }
}
