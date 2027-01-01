namespace Phasmo.Core
{
    /// <summary>The people you can play, in the order Tools/blender/people.py builds them.</summary>
    public static class Cast
    {
        public static readonly string[] Models = { "hunter", "hunter2", "hunter3", "hunter4" };
        public static readonly string[] Labels = { "Older man", "Woman in leather", "Young man", "Woman in a hoodie" };
        public static int Clamp(int n) => n >= 0 && n < Models.Length ? n : 0;
        /// <summary>The recording of a line (an id from Chatter.Lines) in that person's voice.</summary>
        public static string Clip(int look, string id) => Clamp(look) == 0 ? "vo_" + id : "vo_" + (Clamp(look) + 1) + "_" + id;
    }
}
