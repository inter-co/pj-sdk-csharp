namespace Inter.Sdk;

    public class SdkException : Exception {
        public Error Error;

        public SdkException(string message, Error error) : base(message) {
            Error = error;
        }
    }
