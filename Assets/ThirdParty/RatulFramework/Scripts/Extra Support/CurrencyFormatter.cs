using System.Collections;
using TMPro;
using UnityEngine;

public class CurrencyFormatter
{
    public static string FormattedRNACount(int rnaCount, int decimalPlaces = 2)
    {
        if (((long)rnaCount) >= 1000000000000000)
        {
            return $"{((double)rnaCount / 1000000000000000.0).ToString($"F{decimalPlaces}")}Q";
        }
        else if (((long)rnaCount) >= 1000000000000)
        {
            return $"{((double)rnaCount / 1000000000000.0).ToString($"F{decimalPlaces}")}T";
        }
        else if (rnaCount >= 1000000000)
        {
            return $"{((double)rnaCount / 1000000000.0).ToString($"F{decimalPlaces}")}B";
        }
        else if (rnaCount >= 1000000)
        {
            return $"{((double)rnaCount / 1000000.0).ToString($"F{decimalPlaces}")}M";
        }
        else if (rnaCount >= 1000)
        {
            return $"{((double)rnaCount / 1000.0).ToString($"F{decimalPlaces}")}K";
        }
        else
        {
            return rnaCount.ToString();
        }
    }

    public static string FormattedRNACount(ulong rnaCount, int decimalPlaces = 2)
    {
        if (rnaCount >= 1000000000000000)
        {
            return $"{((double)rnaCount / 1000000000000000.0).ToString($"F{decimalPlaces}")}Q";
        }
        else if (rnaCount >= 1000000000000)
        {
            return $"{((double)rnaCount / 1000000000000.0).ToString($"F{decimalPlaces}")}T";
        }
        else if (rnaCount >= 1000000000)
        {
            return $"{((double)rnaCount / 1000000000.0).ToString($"F{decimalPlaces}")}B";
        }
        else if (rnaCount >= 1000000)
        {
            return $"{((double)rnaCount / 1000000.0).ToString($"F{decimalPlaces}")}M";
        }
        else if (rnaCount >= 1000)
        {
            return $"{((double)rnaCount / 1000.0).ToString($"F{decimalPlaces}")}K";
        }
        else
        {
            return rnaCount.ToString();
        }
    }

    public static IEnumerator CountUpAnimation(int startVal, int endVal, TMP_Text textComponent, string preText, string postText, float duration, System.Action OnComplete = null)
    {
        int deltaVal = endVal - startVal;
        int perFrameUpdate = (int)(((float)deltaVal / (float)duration) * Time.deltaTime);
        if (perFrameUpdate < 1)
        {
            perFrameUpdate = 1;
            duration = Time.deltaTime / perFrameUpdate * deltaVal;
        }
        int currentVal = startVal;
        float startTime = Time.time;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            yield return null;
            elapsedTime += Time.deltaTime;
            currentVal += perFrameUpdate;
            if (currentVal < endVal)
            {
                textComponent.text = $"{preText}{FormattedRNACount(currentVal)}{postText}";
            }
        }

        textComponent.text = $"{preText}{FormattedRNACount(endVal)}{postText}";

        OnComplete?.Invoke();
    }

    public static IEnumerator CountUpAnimation(ulong startVal, ulong endVal, TMP_Text textComponent, float duration, System.Action OnComplete = null)
    {
        ulong deltaVal = endVal - startVal;
        int perFrameUpdate = (int)(((double)deltaVal / (double)duration) * Time.deltaTime);
        if (perFrameUpdate < 1)
        {
            perFrameUpdate = 1;
            duration = Time.deltaTime / perFrameUpdate * deltaVal;
        }
        ulong currentVal = startVal;
        float startTime = Time.time;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            yield return null;
            elapsedTime += Time.deltaTime;
            currentVal += (ulong)perFrameUpdate;
            if (currentVal < endVal)
            {
                textComponent.text = FormattedRNACount(currentVal);
            }
        }

        textComponent.text = FormattedRNACount(endVal);

        OnComplete?.Invoke();
    }

    public static IEnumerator CountUpTimeAnimation(int timeInSeconds, TMP_Text textComponent, float duration, System.Action OnComplete = null)
    {
        int perFrameUpdate = (int)(((float)timeInSeconds / duration) * Time.deltaTime);
        perFrameUpdate = perFrameUpdate >= 1 ? perFrameUpdate : 1;
        int currentVal = 0;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            yield return null;
            elapsedTime += Time.deltaTime;
            currentVal += perFrameUpdate;
            if (currentVal < timeInSeconds)
            {
                textComponent.text = FormattedTime(currentVal);
            }
        }

        textComponent.text = FormattedTime(timeInSeconds);

        OnComplete?.Invoke();
    }

    static string FormattedTime(int seconds)
    {
        int secs = seconds % 60;
        int mins = seconds / 60;
        int hrs = mins / 60;
        mins = mins % 60;

        return $"{hrs.ToString("00")}hrs : {mins.ToString("00")}mins : {secs.ToString("00")}secs";
    }
}
