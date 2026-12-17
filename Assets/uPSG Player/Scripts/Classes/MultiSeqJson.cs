using System.Collections.Generic;

namespace uPSG
{
    /**** v1.0.0 ****/

    [System.Serializable]
    public class MultiSeqJson
    {
        public List<SeqJson> seqJsonList;
        public MultiSeqJson()
        {
            seqJsonList = new();
        }
    }
}