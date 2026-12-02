using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using DG.Tweening;

using RatulFramework.Utility;

using UnityEngine;
using UnityEngine.Splines;

using Random = UnityEngine.Random;

public static class RTExtension
{
    public static void RTE_PunchRotate(this Transform t, float duration, float punchScale, float punchRotate)
    {
        t.DOPunchScale(Vector3.one * punchScale, duration, 1);
        Vector3 initilaRotation = t.localEulerAngles;
        t.DOLocalRotate(initilaRotation.RTE_ModifyThisVector(0, 0, punchRotate), duration / 2).OnComplete(() =>
        {
            t.DOLocalRotate(initilaRotation, duration / 2);
        });
    }

    public static Quaternion RTE_GetSplineRotation(this SplineContainer splineContainer, float t)
    {
        Vector3 tangent = splineContainer.EvaluateTangent(t);
        Vector3 upVector = splineContainer.EvaluateUpVector(t);

        return Quaternion.LookRotation(tangent, upVector);
    }

    public static void RemapCameraSize(this Camera targetCamera, List<Vector3> points, GbPadding padding)
    {
        bool orthographicCamera = targetCamera.orthographic;
        float leftMargin = 0, rightMargin = 0, upMargin = 0, downMargin = 0;
        Vector3 center = Vector3.zero;
        for (int i = 0; i < points.Count; i++)
        {
            if (leftMargin > points[i].x)
            {
                leftMargin = points[i].x - padding.Left;
            }
            if (rightMargin < points[i].x)
            {
                rightMargin = points[i].x + padding.Right;
            }
            if (upMargin < points[i].z)
            {
                upMargin = points[i].z + padding.Up;
            }
            if (downMargin > points[i].z)
            {
                downMargin = points[i].z - padding.Down;
            }
            //center += points[i];
        }

        Vector3 left = new Vector3(leftMargin, 0, 0);
        Vector3 right = new Vector3(rightMargin, 0, 0);
        Vector3 up = new Vector3(0, 0, upMargin);
        Vector3 down = new Vector3(0, 0, downMargin);

        center = (left + right + up + down) / 4f;

        //targetCamera.transform.LookAt(center); // Rotation Adjusted
        targetCamera.transform.position = new Vector3((left.x + right.x) / 2f, targetCamera.transform.position.y, (up.z + down.z) / 2f);
        Vector3 eularAngle = targetCamera.transform.eulerAngles;
        targetCamera.transform.eulerAngles = new Vector3(90, 0, 0);

        float size = 0;
        float mappingSpeed = 0.1f;
        int count = 0;
        do
        {
            if (orthographicCamera)
            {
                mappingSpeed = 0.1f;
                size += mappingSpeed;
                targetCamera.orthographicSize = size;
            }
            else
            {
                mappingSpeed = 2f;
                size += mappingSpeed;
                targetCamera.fieldOfView = size;
            }

            if (++count > 1000)
            {
                Debug.LogError("Infinity Loop Detected.");
                break;
            }

        } while (
        left.RTE_IsOffScreen(targetCamera)
        || right.RTE_IsOffScreen(targetCamera)
        || up.RTE_IsOffScreen(targetCamera)
        || down.RTE_IsOffScreen(targetCamera));

        targetCamera.transform.eulerAngles = eularAngle;

        Vector3 pos = GetWorldTouchPosition(targetCamera.transform.gameObject);
        targetCamera.transform.position = targetCamera.transform.position.RTE_ModifyThisVector(0, 0, -(center - pos).magnitude);

        Vector3 GetWorldTouchPosition(GameObject go)
        {
            Plane floorPlane = new Plane(Vector3.up, Vector3.zero);

            // Create a ray starting from this object and pointing straight down
            Ray ray = new Ray(go.transform.position, go.transform.forward);

            // Check for intersection and get distance
            if (floorPlane.Raycast(ray, out float enter))
            {
                // Get the precise world space point where the ray hits the plane
                Vector3 hitPoint = ray.GetPoint(enter);

                // Do something with hitPoint...
                Debug.DrawLine(ray.origin, hitPoint, Color.red);
                return hitPoint;
            }
            return -Vector3.zero * 10000;
        }
    }



    public static void DelayCall(this MonoBehaviour monoBehaviour, float delay, Action action)
    {
        RTTools.Instance.rtFunctionManager.ExecuteAfterWaiting(delay, action);
    }

    public static Vector3 RTE_ModifyThisVector(this Vector3 original, float x = 0, float y = 0, float z = 0)
    {
        Vector3 result = original;
        result.x += x;
        result.y += y;
        result.z += z;
        return result;
    }

    public static Transform RTE_GetLastChild(this Transform t)
    {
        return t.childCount > 0 ? t.GetChild(t.childCount - 1) : null;
    }

    public static Transform RTE_GetFirstChild(this Transform t)
    {
        return t.childCount > 0 ? t.GetChild(0) : null;
    }

    public static Vector3 RTE_ModifyThisVector(this Vector3 original, Vector3 value)
    {
        return original.RTE_ModifyThisVector(value.x, value.y, value.z);
    }

    public static Vector3 RTE_Random3DDirection(this Vector3 original, float magnitude = 1f)
    {
        return original + UnityEngine.Random.insideUnitSphere * magnitude;
    }


    public static void RTE_StartAnimationWithOffset(this Animator anim, string stateName, float transitionDuration, float normalizedOffset)
    {
        anim.CrossFadeInFixedTime(stateName, transitionDuration, -1, normalizedOffset);
    }

    public static List<Transform> RTE_GetChildrenWithTag(this Transform transform, string tag, bool only_Immidiate_Children = true, List<Transform> childrenList = null)
    {
        if (transform.childCount == 0)
        {
            return null;
        }

        if (childrenList == null)
        {
            childrenList = new List<Transform>();
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            if (transform.GetChild(i).CompareTag(tag))
            {
                childrenList.Add(transform);
            }

            if (!only_Immidiate_Children)
                RTE_GetChildrenWithTag(transform.GetChild(i), tag, only_Immidiate_Children, childrenList);
        }

        return childrenList;
    }

    public static float RTE_InverseLerp(Vector3 a, Vector3 b, Vector3 value)
    {
        Vector3 AB = b - a;
        Vector3 AV = value - a;
        return Vector3.Dot(AV, AB) / Vector3.Dot(AB, AB);
    }

    public static void RTE_SqueezeEffect(this Transform target, SqueezableData squeezableData, float duration, Action action = null)
    {
#if DOTWEEN
        target.DOScale(Vector3.one.RTE_ModifyThisVector(-squeezableData.squeezeUpValue, squeezableData.bumpUpValue, -squeezableData.squeezeUpValue), duration / 2).SetEase(Ease.InOutQuart).OnComplete(() =>
        {
            target.DOScale(Vector3.one.RTE_ModifyThisVector(squeezableData.squeezeDownValue, -squeezableData.bumpDownValue, squeezableData.squeezeDownValue), duration / 2).SetEase(Ease.InOutQuart).OnComplete(() =>
            {
                target.DOScale(Vector3.one, duration / 4).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    action?.Invoke();
                });
            }).SetEase(Ease.InQuint);
        }).SetEase(Ease.OutQuint);
#else
        Debug.LogError("DO TWEEN not installed");
#endif
    }

    public static void RTE_Shuffle<T>(this IList<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
    public static T RTE_Get_A_Random_List_Item<T>(this List<T> tList) where T : new()
    {
        return tList[Random.Range(0, tList.Count)];
    }

    public static List<T> RTE_RandomizeThisList<T>(this List<T> tList) where T : new()
    {
        for (int i = 0; i < tList.Count; i++)
        {
            T temp = tList[i];
            int randomIndex = Random.Range(i, tList.Count);
            tList[i] = tList[randomIndex];
            tList[randomIndex] = temp;
        }
        return tList;
    }

    public static void RTE_ToFloat(this float value, float destinationValue, float time, Action<float> OnUpdate = null, Action OnComplete = null)
    {
#if DOTWEEN
        DOTween.To(() => value, x => value = x, destinationValue, time)
            .OnUpdate(() =>
            {
                //Debug.Log(Mathf.Sin(value * Mathf.Rad2Deg));
                OnUpdate?.Invoke(value);
            }).OnComplete(() =>
            {
                OnComplete?.Invoke();
            });
#else
        Debug.LogError("DO TWEEN not installed");
#endif
    }

    public static int RTE_Get_Enum_Count(this Enum _enum)
    {
        return Enum.GetNames(_enum.GetType()).Length;
    }

    public static T RTE_Get_A_Random_Enum<T>(this T _enum) where T : Enum
    {
        // Get all possible values of this specific enum type as an array
        Array values = Enum.GetValues(_enum.GetType());

        // Pick a random index (Unity's Random.Range is exclusive of the max value)
        int randomIndex = UnityEngine.Random.Range(0, values.Length);

        // Return the value casted back to your specific Enum type
        return (T)values.GetValue(randomIndex);
    }

    public static string RTE_Placement(this int value)
    {
        string placement = "";
        switch (value)
        {
            case 1:
                placement = "st";
                break;
            case 2:
                placement = "nd";
                break;
            case 3:
                placement = "rd";
                break;
            default:
                placement = "th";
                break;
        }
        return placement;
    }

    public static float RTE_Get_Angle(this Transform transform, Vector3 direction, Vector3 axis)
    {
        return -Vector3.SignedAngle(direction, transform.forward, axis);
    }

    public static bool RTE_IsInLayerMask(this LayerMask mask, GameObject obj)
    {
        return (mask.value & (1 << obj.layer)) > 0;
    }

    public static void RTE_SetClip(this Animator anim, string statName, AnimationClip clip, float animationSpeed = 1)
    {
        AnimatorOverrideController aoc = new AnimatorOverrideController(anim.runtimeAnimatorController);
        var anims = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (var a in aoc.animationClips)
        {
            if (a.name.Equals(statName))
            {
                //Debug.LogError($"{a.Name} == {clip.Name}");
                anims.Add(new KeyValuePair<AnimationClip, AnimationClip>(a, clip));
            }
            else
            {
                //Debug.LogError($"{a.Name} != {statName}");
                anims.Add(new KeyValuePair<AnimationClip, AnimationClip>(a, a));
            }
        }
        aoc.ApplyOverrides(anims);
        anim.runtimeAnimatorController = aoc;
        anim.speed = animationSpeed;
    }

    public static void RTE_SetClip(this RuntimeAnimatorController runtimeConctroller, string statName, AnimationClip clip, float animationSpeed = 1)
    {
        AnimatorOverrideController aoc = new AnimatorOverrideController(runtimeConctroller);
        var anims = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (var a in aoc.animationClips)
        {
            if (a.name.Equals(statName))
            {
                //Debug.LogError($"{a.Name} == {clip.Name}");
                anims.Add(new KeyValuePair<AnimationClip, AnimationClip>(a, clip));
            }
            else
            {
                //Debug.LogError($"{a.Name} != {statName}");
                anims.Add(new KeyValuePair<AnimationClip, AnimationClip>(a, a));
            }
        }
        aoc.ApplyOverrides(anims);
        runtimeConctroller = aoc;
    }

    public static void RTE_Reset(this Transform transfrom)
    {
        transfrom.localPosition = Vector3.zero;
        transfrom.localEulerAngles = Vector3.zero;
        transfrom.localScale = Vector3.one;
    }

    public static void RTE_Rotate_ClockWise_Up(this Transform transform)
    {
        transform.eulerAngles = transform.eulerAngles.RTE_ModifyThisVector(0, 90, 0);
    }

    public static bool RTE_IsOffScreen(this Vector3 position, Camera camera)
    {
        Vector3 viewPos = camera.WorldToViewportPoint(position);
        if (viewPos.x >= 0 && viewPos.x <= 1 && viewPos.y >= 0 && viewPos.y <= 1 && viewPos.z > 0)
            return false;
        else
            return true;
    }

    public static Vector2 RTE_OffScreenIndicatorPoint(this Transform transform, Camera camera, Vector2 iconOffset)
    {
        Vector2 point = Vector2.zero;
        Vector3 viewPos = camera.WorldToScreenPoint(transform.position);
        point.x = Mathf.Clamp(viewPos.x, 0, Screen.width);
        point.y = Mathf.Clamp(viewPos.y, 0, Screen.height);

        point.x += iconOffset.x * (point.x > (Screen.width / 2) ? -1 : 1);
        point.y += iconOffset.y * (point.y > (Screen.height / 2) ? -1 : 1);

        return point;
    }

    public static bool RTE_IsGrounded(this Transform transform, Vector3 raycastOffse, float groundThreshold, int groundLayer)
    {
        return Physics.Raycast(transform.position + raycastOffse, Vector3.down, groundThreshold, groundLayer);
    }

    public static void RTE_TryUpdateShapeToAttachedSprite(this PolygonCollider2D collider)
    {
        collider.RTE_UpdateShapeToSprite(collider.GetComponent<SpriteRenderer>().sprite);
    }

    public static void RTE_UpdateShapeToSprite(this PolygonCollider2D collider, Sprite sprite)
    {
        // ensure both valid
        if (collider != null && sprite != null)
        {
            // update count
            collider.pathCount = sprite.GetPhysicsShapeCount();

            // new paths variable
            List<Vector2> path = new List<Vector2>();

            // loop path count
            for (int i = 0; i < collider.pathCount; i++)
            {
                // clear
                path.Clear();
                // get shape
                sprite.GetPhysicsShape(i, path);
                // set path
                collider.SetPath(i, path.ToArray());
            }
        }
    }

    public static Vector3 RTE_ClampVector(this Vector3 value, Vector3 minVector, Vector3 maxVector)
    {
        value.x = Mathf.Clamp(value.x, minVector.x, maxVector.x);
        value.y = Mathf.Clamp(value.y, minVector.y, maxVector.y);
        value.z = Mathf.Clamp(value.z, minVector.z, maxVector.z);
        return value;
    }

    public static Texture2D RTE_Texture2D(this RenderTexture renderTexture)
    {
        Texture2D tex = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
        var old_rt = RenderTexture.active;
        RenderTexture.active = renderTexture;

        tex.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        tex.Apply();

        RenderTexture.active = old_rt;
        return tex;
    }

    public static void RTE_DestroyAllChild(this Transform transform, bool imidiatly = false)
    {
        for (int i = transform.childCount - 1; i > -1; i--)
        {
            if (imidiatly)
                GameObject.DestroyImmediate(transform.GetChild(i).gameObject);
            else
                GameObject.Destroy(transform.GetChild(i).gameObject);
        }
    }

    public static Color RTE_GetRandomColor()
    {
        return Random.ColorHSV();
    }

    public static RaycastHit RTE_GetRaycastHitPoint(this Transform t, Vector3 direction, int layerMask)
    {
        RaycastHit hit;
        Physics.Raycast(new Ray(t.position, direction), out hit, Mathf.Infinity, layerMask);
        return hit;
    }

    public static RaycastHit RTE_GetRaycastHitPoint(this Transform t, Vector3 direction, Vector3 positionOffset, float distance, int layerMask)
    {
        RaycastHit hit;
        Physics.Raycast(new Ray(t.position + positionOffset, direction), out hit, distance, layerMask);
        return hit;
    }

    public static void RTE_GetRaycastFromScreenTouch(ref this RaycastHit hit, Vector3 offset, int layerMask = 1)
    {
        Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition + offset), out hit, Mathf.Infinity, layerMask);
        //return hit;
    }

    // Generate random normalized direction
    public static Vector2 RTE_GetRandomDirection2D()
    {
        return new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
    }

    // Generate random normalized direction
    public static Vector3 RTE_GetRandomDirection3D()
    {
        return new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
    }

    public static GameObject RTE_ActiveChild(this Transform transform)
    {
        return transform.RTE_ActiveChild(Random.Range(0, transform.childCount));
    }

    public static GameObject RTE_ActiveChild(this Transform transform, int childIndex)
    {
        GameObject go = null;
        for (int i = 0; i < transform.childCount; i++)
        {
            if (i == childIndex)
            {
                go = transform.GetChild(i).gameObject;
            }
            transform.GetChild(i).gameObject.SetActive(i == childIndex);
        }
        return go;
    }

    public static GameObject RTE_ActiveChild(this Transform transfrom, GameObject gameObject)
    {
        GameObject go = null;
        for (int i = 0; i < transfrom.childCount; i++)
        {
            if (transfrom.GetChild(i).gameObject == gameObject)
            {
                go = transfrom.GetChild(i).gameObject;
            }
            transfrom.GetChild(i).gameObject.SetActive(transfrom.GetChild(i).gameObject == gameObject);
        }
        return go;
    }

    public static GameObject RTE_ActiveChild(this Transform transfrom, string name)
    {
        GameObject go = null;
        for (int i = 0; i < transfrom.childCount; i++)
        {
            if (transfrom.GetChild(i).gameObject.name.Equals(name))
            {
                go = transfrom.GetChild(i).gameObject;
            }
            transfrom.GetChild(i).gameObject.SetActive(transfrom.GetChild(i).name.Equals(name));
        }
        return go;
    }

    public static string RTE_GetPascalCase(this string str)
    {
        string input = str;

        // 1. Replace separators with spaces
        string withSpaces = input.Replace("_", " ");

        // 2. Use TextInfo.ToTitleCase
        // Note: ToTitleCase does not lowercase all-caps words unless you call ToLower() first
        TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;
        string pascalCase = textInfo.ToTitleCase(withSpaces.ToLower());
        return pascalCase;
    }

    public static Transform RTE_GetClosestTransform(this Transform t, List<Transform> list)
    {
        List<Transform> transforms = list.OrderBy(i => Vector3.Distance(t.position, i.position)).ToList();
        return transforms.Count > 0 ? transforms[0] : null;
    }

    public static RaycastHit[] RTE_Get_Surrounding_Enemies(this Transform transform, float radious, LayerMask enemyLayer)
    {
        return Physics.SphereCastAll(transform.position, radious, Vector3.one, radious / 2, enemyLayer);
    }

    public static void UI_Linerenderer(this RectTransform lineImageRect, RectTransform point1, RectTransform point2, float lineWidth)
    {
        Vector2 dotPositionA, dotPositionB;
        dotPositionA = point1.anchoredPosition;
        dotPositionB = point2.anchoredPosition;

        Vector2 dir = (dotPositionB - dotPositionA).normalized;
        float distance = Vector2.Distance(dotPositionA, dotPositionB);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        lineImageRect.sizeDelta = new Vector2(lineWidth, distance);
        lineImageRect.anchoredPosition = dir * distance * 0.5f;
        lineImageRect.localEulerAngles = new Vector3(0, 0, angle - 90);
    }

}
