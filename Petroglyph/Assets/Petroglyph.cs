using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class Petroglyph : MonoBehaviour
{

    public KMBombInfo Bomb;
    public KMAudio Audio;

    public KMSelectable[] Buttons;
    public SpriteRenderer[] BlindsSR;
    public Sprite[] Blinds;

    static int ModuleIdCounter = 1;
    int ModuleId;
    private bool ModuleSolved;

    int SelectedTable;
    int FaultyCol;
    int FaultyRow;
    int Goal;

    List<int> NotUsedBlinds = new List<int>();
    List<int> FaultyCells = new List<int>();

    Coroutine[] buttonAnims = new Coroutine[16];

    void Awake()
    {
        ModuleId = ModuleIdCounter++;
        foreach (KMSelectable b in Buttons)
        {
            b.OnInteract += delegate () { BlindPress(b); return false; };
            b.OnInteractEnded += delegate () { BlindRelease(b); };
        }
    }

    private static readonly int[][] Tables = new int[][] {
        new int[] { 10, 17, 15, 12, 1, 21, 3, 11, 22, 2, 5, 7, 4, 13, 19, 14},
        new int[] { 22, 15, 19, 13, 14, 10, 9, 17, 4, 5, 18, 2, 21, 8, 12, 6},
        new int[] { 13, 9, 19, 10, 16, 15, 1, 14, 7, 2, 3, 11, 5, 18, 4, 22},
        new int[] { 11, 19, 3, 7, 12, 8, 17, 4, 20, 6, 13, 10, 22, 14, 16, 21},
    };

    void BlindPress(KMSelectable Btn)
    {
        for (int i = 0; i < 16; i++)
        {
            if (Buttons[i] == Btn)
            {
                Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, Buttons[i].transform);
                Buttons[i].AddInteractionPunch(0.5f);
                if (buttonAnims[i] != null)
                    StopCoroutine(buttonAnims[i]);
                buttonAnims[i] = StartCoroutine(PressAnimation(i, true));

                if (ModuleSolved)
                    return;

                int col = i % 4;
                int row = i / 4;
                if (i == Goal)
                {
                    Debug.LogFormat("[Petroglyph #{0}] Correctly pressed the button at column {1}, row {2}. Module solved.", ModuleId, col + 1, row + 1);
                    ModuleSolved = true;
                    GetComponent<KMBombModule>().HandlePass();
                }
                else
                {
                    Debug.LogFormat("[Petroglyph #{0}] Incorrectly pressed the button at column {1}, row {2}. Strike.", ModuleId, col + 1, row + 1);
                    GetComponent<KMBombModule>().HandleStrike();
                }
            }
        }
    }

    void BlindRelease(KMSelectable Btn)
    {
        for (int i = 0; i < 16; i++)
        {
            if (Buttons[i] == Btn)
            {
                if (buttonAnims[i] != null)
                    StopCoroutine(buttonAnims[i]);
                buttonAnims[i] = StartCoroutine(PressAnimation(i, false));

            }
        }
    }

    void Start()
    {
        FaultyCol = Rnd.Range(0, 4);
        FaultyRow = Rnd.Range(0, 4);
        SelectedTable = Rnd.Range(0, 4);
        for (int i = 0; i < 16; i++)
        {
            BlindsSR[i].sprite = Blinds[Tables[SelectedTable][i] - 1]; //-1 because I could not be fucked to -1 in the tables themselves
        }
        for (int i = 0; i < 22; i++)
        {
            if (!Tables[SelectedTable].Contains(i + 1))
            {
                NotUsedBlinds.Add(i + 1);
                NotUsedBlinds.Shuffle();
            }
        }
        Debug.LogFormat("[Petrogylph #{0}] Selected Table #{1}.", ModuleId, SelectedTable + 1);
        Debug.LogFormat("[Petrogylph #{0}] Column {1} is faulty. Row {2} is faulty.", ModuleId, FaultyCol + 1, FaultyRow + 1);
        for (int i = 0; i < 16; i++)
        {
            if ((i % 4 == FaultyCol || i / 4 == FaultyRow) && !FaultyCells.Contains(i))
            {
                FaultyCells.Add(i);
            }
            if (i % 4 == FaultyCol && i / 4 == FaultyRow)
            {
                Goal = i;
            }
        }

        for (int i = 0; i < 6; i++)
        {
            BlindsSR[FaultyCells[i]].sprite = Blinds[NotUsedBlinds[i] - 1];
        }
        if (Goal == 15)
        {
            BlindsSR[FaultyCells[6]].sprite = Blinds[Tables[SelectedTable][3] - 1];
        }
        else
        {
            BlindsSR[FaultyCells[6]].sprite = Blinds[Tables[SelectedTable][FaultyCells[0]] - 1];
        }
    }

    private IEnumerator PressAnimation(int button, bool isPressIn)
    {
        float fX = (button % 4) * 0.03f - 0.045f;
        float fZ = (button / 4) * -0.03f + 0.045f;
        var obj = Buttons[button].gameObject;
        var startPos = obj.transform.localPosition.y;
        var endPos = isPressIn ? -0.005f : 0f;
        var duration = 0.1f;
        var elapsed = 0f;
        while (elapsed < duration)
        {
            obj.transform.localPosition = new Vector3(fX, Easing.InOutQuad(elapsed, startPos, endPos, duration), fZ);
            yield return null;
            elapsed += Time.deltaTime;
        }
        obj.transform.localPosition = new Vector3(fX, endPos, fZ);
    }

#pragma warning disable 414
    private readonly string TwitchHelpMessage = @"Use !{0} A1 to press the button in Column A, Row 1. Columns are A-D from left to right. Rows are 1-4 from top to bottom. Use !{0} LUCKY if you're feeling lucky today.";
#pragma warning restore 414

    IEnumerator ProcessTwitchCommand(string Command)
    {
        Command = Command.Trim().ToLowerInvariant();
        var m = Regex.Match(Command, @"^\s*lucky\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (m.Success)
        {
            yield return null;
            Buttons[Rnd.Range(0, 16)].OnInteract();
            yield break;
        }
        m = Regex.Match(Command, @"^\s*(?:(press|submit)\s+)?(?<col>[a-d])(?<row>[1-4])\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!m.Success)
            yield break;
        yield return null;
        var col = m.Groups["col"].Value[0] - 'a';
        var row = m.Groups["row"].Value[0] - '1';
        Buttons[row * 4 + col].OnInteract();
        yield break;
    }

    IEnumerator TwitchHandleForcedSolve()
    {
        yield return null;
        Buttons[Goal].OnInteract();
        yield break;
    }
}
