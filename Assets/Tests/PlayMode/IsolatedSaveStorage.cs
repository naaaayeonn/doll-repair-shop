using System;
using System.IO;
using DollShop.Core;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.PlayTests
{
    [SetUpFixture]
    public sealed class IsolatedSaveStorage
    {
        [OneTimeSetUp] public void SetUp() => SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/W5PlaySaves",Guid.NewGuid().ToString("N"))));
        [OneTimeTearDown] public void TearDown()
        {
            // Stop the persistent autosave owner before restoring the real storage location.
            if (DollShop.View.GameFlowController.Instance != null)
                UnityEngine.Object.DestroyImmediate(DollShop.View.GameFlowController.Instance.gameObject);
            SaveSystem.UseDirectory(null);
        }
    }
}
