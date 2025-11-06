using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;
using Math = ExMath;

public class Petroglyph : MonoBehaviour {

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

   void Awake () { //Avoid doing calculations in here regarding edgework. Just use this for setting up buttons for simplicity.
      ModuleId = ModuleIdCounter++;
      GetComponent<KMBombModule>().OnActivate += Activate;
      
      foreach (KMSelectable b in Buttons) {
          b.OnInteract += delegate () { BlindPress(b); return false; };
      }
      
   }

   int[][] Tables = new int[][] {
      new int[] { 10, 17, 15, 12, 1, 21, 3, 11, 22, 2, 5, 7, 4, 13, 19, 14},
      new int[] { 22, 15, 19, 13, 14, 10, 9, 17, 4, 5, 18, 2, 21, 8, 12, 6},
      new int[] { 13, 9, 19, 10, 16, 15, 1, 14, 7, 2, 3, 11, 5, 18, 4, 22},
      new int[] { 11, 19, 3, 7, 12, 8, 17, 4, 20, 6, 13, 10, 22, 14, 16, 21},
   };

   void BlindPress (KMSelectable Btn) {
      for (int i = 0; i < 16; i++) {
         if (Buttons[i] == Btn) {
            if (i == Goal) {
               GetComponent<KMBombModule>().HandlePass();
            }
            else {
               GetComponent<KMBombModule>().HandleStrike();
            }
         }
      }
   }

   void OnDestroy () { //Shit you need to do when the bomb ends
      
   }

   void Activate () { //Shit that should happen when the bomb arrives (factory)/Lights turn on

   }

   void Start () { //Shit that you calculate, usually a majority if not all of the module

      FaultyCol = Rnd.Range(0, 4);
      FaultyRow = Rnd.Range(0, 4);
      SelectedTable = Rnd.Range(0, 4);
      for (int i = 0; i < 16; i++) {
         BlindsSR[i].sprite = Blinds[Tables[SelectedTable][i] - 1]; //-1 because I could not be fucked to -1 in the tables themselves
      }
      for (int i = 0; i < 22; i++) {
         if (!Tables[SelectedTable].Contains(i + 1)) {
            NotUsedBlinds.Add(i + 1);
            NotUsedBlinds.Shuffle();
         }
      }
      Debug.Log(FaultyRow);
      Debug.Log(FaultyCol);
      for (int i = 0; i < 16; i++) {
         if ((i % 4 == FaultyCol || i / 4 == FaultyRow) && !FaultyCells.Contains(i)) {
            FaultyCells.Add(i);
            Debug.Log(i);
         }
         if (i % 4 == FaultyCol && i / 4 == FaultyRow) {
            Goal = i;
         }
      }

      for (int i = 0; i < 6; i++) {
         BlindsSR[FaultyCells[i]].sprite = Blinds[NotUsedBlinds[i] - 1];
      }
      if (Goal == 15) {
         BlindsSR[FaultyCells[6]].sprite = Blinds[Tables[SelectedTable][3] - 1];
      }
      else {
         BlindsSR[FaultyCells[6]].sprite = Blinds[Tables[SelectedTable][FaultyCells[0]] - 1];
      }
   }

   void Update () { //Shit that happens at any point after initialization

   }

   void Solve () {
      GetComponent<KMBombModule>().HandlePass();
   }

   void Strike () {
      GetComponent<KMBombModule>().HandleStrike();
   }

#pragma warning disable 414
   private readonly string TwitchHelpMessage = @"Use !{0} # to press that number in reading order. Use !{0} LUCKY if you're feeling lucky today";
#pragma warning restore 414

   IEnumerator ProcessTwitchCommand (string Command) {
      yield return null;
      Command = Command.Trim().ToUpper();
      if (Command == "LUCKY") {
         Buttons[Rnd.Range(0, 16)].OnInteract();
      }
      else {
         int number = 0;
         bool p = int.TryParse(Command, out number);
         number--;
         if (p && number < 16 && number >= 0) {
            Buttons[number].OnInteract();
         }
         else {
            yield return "sendtochaterror I don't understand!";
            yield break;
         }
      }
   }

   IEnumerator TwitchHandleForcedSolve () {
      yield return null;
   }
}
