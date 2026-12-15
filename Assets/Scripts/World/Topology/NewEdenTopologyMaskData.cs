namespace EternalGalaxy.World.Topology
{
    [System.Serializable]
    public sealed class NewEdenTopologyMaskData
    {
        public string version;
        public string status;
        public string source;
        public float resolution_degrees;
        public int width;
        public int height;
        public float longitude_center_start;
        public float latitude_center_start;
        public string[] rows;

        public bool IsValid
        {
            get
            {
                if (width != 720 || height != 360
                    || rows == null || rows.Length != height
                    || resolution_degrees != 0.5f
                    || longitude_center_start != -179.75f || latitude_center_start != -89.75f)
                    return false;

                for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
                {
                    if (string.IsNullOrEmpty(rows[rowIndex]) || rows[rowIndex].Length != width)
                        return false;

                    for (int columnIndex = 0; columnIndex < width; columnIndex++)
                    {
                        char code = rows[rowIndex][columnIndex];
                        if (code != 'O' && code != 'L' && code != 'W'
                            && code != 'K' && code != 'S')
                            return false;
                    }
                }
                return true;
            }
        }
    }
}
