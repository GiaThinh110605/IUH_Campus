using NUnit.Framework;
using UnityEditor;

namespace IUHCampus.Guardian.Backend.Tests
{
    // Lượt 6: the phone/laptop talks to the Docker backend over plain HTTP on the LAN (http://192.168.x.x:5001).
    // With "Allow downloads over HTTP" = Not Allowed, Unity only permits localhost, and on iOS it also
    // controls the App Transport Security exception.
    public sealed class BackendBuildSettingsTests
    {
        [Test] public void PlainHttpToLanBackend_IsAllowedInBuilds()
        {
            Assert.AreEqual(InsecureHttpOption.AlwaysAllowed, PlayerSettings.insecureHttpOption);
        }
    }
}
