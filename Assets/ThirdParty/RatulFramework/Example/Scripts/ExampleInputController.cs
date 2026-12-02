using UnityEngine;

public class ExampleInputController : ExampleGameBehaviour
{
    public GameObject boxPrefab;

    public override void Awake()
    {
        base.Awake();

    }

    public override void Start()
    {
        base.Start();

        if (rtTools.poolManager.GetItemCount(boxPrefab) == 0)
        {
            rtTools.poolManager.PrePopulateItem(boxPrefab, 1);
        }
    }


    // Update is called once per frame
    void Update()
    {
        if (!currentGameState.Equals(RTGameState.PLAYING)) return;

        if (Input.GetMouseButtonDown(0))
        {
            GameObject exampleBoxObj = rtTools.poolManager.Instantiate(boxPrefab, Vector3.up, Quaternion.identity);
            ExampleBox exampleBox = exampleBoxObj.GetComponent<ExampleBox>();
            exampleGameManager.CreateBox(exampleBox);
        }
    }
}