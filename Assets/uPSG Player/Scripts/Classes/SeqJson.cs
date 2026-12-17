using System.Collections.Generic;

namespace uPSG
{
    /**** v1.0.0 ****/

    [System.Serializable]
    public class SeqJson
    {
        public int jsonTickPerNote;
        public List<SeqEvent> jsonSeqList;
        public SeqJson()
        {
            jsonSeqList = new();
        }
    }
}
