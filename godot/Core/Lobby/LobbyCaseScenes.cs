namespace G3MM4.Lobby
{
    /// <summary>
    /// Where a case's world scene lives. Unity loaded a case by scene name (<c>CaseData.WorldSceneName</c>,
    /// or the name format applied to the case id) from Build Settings; Godot loads by path, so the name
    /// goes through a path format: "Case01Test" → "res://Scenes/Cases/Case01Test.tscn".
    /// </summary>
    public static class LobbyCaseScenes
    {
        public const string DefaultNameFormat = "{0}Test";
        public const string DefaultPathFormat = "res://Scenes/Cases/{0}.tscn";

        public static string SceneName(string worldSceneName, string caseId, string nameFormat) =>
            !string.IsNullOrWhiteSpace(worldSceneName)
                ? worldSceneName
                : string.Format(string.IsNullOrWhiteSpace(nameFormat) ? DefaultNameFormat : nameFormat, caseId);

        public static string ScenePath(string sceneName, string pathFormat) =>
            string.Format(string.IsNullOrWhiteSpace(pathFormat) ? DefaultPathFormat : pathFormat, sceneName);
    }
}
