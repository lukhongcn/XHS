using XHS.Model;

namespace XHS.IDAL
{
    public interface ILabelBindingFailure
    {
        bool Insert(LabelBindingPdaScanFailureInfo info);
        System.Collections.Generic.List<LabelBindingPdaScanFailureInfo> GetRecords(
            string scanRawCode,
            string failureType,
            string scanFlowCode,
            System.DateTime startTime,
            System.DateTime endTime);
    }
}

