namespace Hl7.Core.Tests
{
    public static class Samples
    {
        public const string MshLine = "MSH|^~\\&|SENDAPP|SENDFAC|RECVAPP|RECVFAC|20261230120000||ADT^A01^ADT_A01|MSG00001|P|2.5";
        public const string PidLine = "PID|1||12345^^^HOSP^MR~67890^^^STATE^SS||DOE^JOHN^Q||19800101|M";
        public const string AdtA01 = MshLine + "\r" + PidLine + "\r";
    }
}
