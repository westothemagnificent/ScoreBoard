using System.Runtime.CompilerServices;


namespace MissionToMarsCommon;

public static partial class Debugger {

	public static Verbosity verbosity {
		get;

		set {

			if (field == value) return;

			
			switch(value) {

				case Verbosity.NONE:
					displayErrorLevel = ShowErrorLevels.NONE;
					
					callerInfoSimple = ShowErrorLevels.NONE;
					callerInfoAll = ShowErrorLevels.NONE;
					break;

                case Verbosity.HIGH_PRIORITY_ONLY:
					displayErrorLevel = ShowErrorLevels.HIGH_PRIORITY_ONLY;
					
					callerInfoSimple = ShowErrorLevels.NONE;
					callerInfoAll = ShowErrorLevels.HIGH_PRIORITY_ONLY;
					break;
                
                case Verbosity.NORMAL:
					displayErrorLevel = ShowErrorLevels.ALL;
					
					callerInfoSimple = ShowErrorLevels.NONE;
					callerInfoAll = ShowErrorLevels.HIGH_PRIORITY_ONLY;
					break;
				
				case Verbosity.ALL:
					displayErrorLevel = ShowErrorLevels.ALL;
					
					callerInfoSimple = ShowErrorLevels.NONE;
					callerInfoAll = ShowErrorLevels.ALL;
					break;

			}
			
			print("Debugger verbosity changed! Above log(s) may have a incorrect verbosity", ErrorLevel.WARNING);

			field = value;
		}

	} = Verbosity.NORMAL;

    public static Action<string> outputLineFunction = Console.WriteLine;
    public static Action<string> errorOutputLineFunction = Console.Error.WriteLine;
    public static Action<ushort> quitFunction = (ushort code) => Environment.Exit(code);
    
    private static ShowErrorLevels displayErrorLevel = ShowErrorLevels.ALL;

	private static ShowErrorLevels callerInfoSimple = ShowErrorLevels.NONE;

	private static ShowErrorLevels callerInfoAll = ShowErrorLevels.HIGH_PRIORITY_ONLY;

    // api

    public static void print(
		object pMessage,
		ErrorLevel pErrorLevel = ErrorLevel.INFO,
		CallerInfoMode pCallerInfoMode = CallerInfoMode.AUTO,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	){
        writeLine(pMessage, pErrorLevel, pCallerInfoMode, pMemberName, pFilePath, pLineNumber);
    }

    public static void printError(
		object pMessage,
		CallerInfoMode pCallerInfoMode = CallerInfoMode.AUTO,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	){
        writeLine(pMessage, ErrorLevel.ERROR, pCallerInfoMode, pMemberName, pFilePath, pLineNumber);
    }
    
    public static void fatalError(
		object pMessage,
		ushort pErrorCode,
		CallerInfoMode pCallerInfoMode = CallerInfoMode.AUTO,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        writeLine(pMessage, ErrorLevel.FATAL_ERROR, pCallerInfoMode, pMemberName, pFilePath, pLineNumber);

#if DEBUG
        if (System.Diagnostics.Debugger.IsAttached) {
            System.Diagnostics.Debugger.Break();
        }
#endif

        // Quit

        quitFunction(pErrorCode);
    }

    // Exits cleanly with code 0
    public static void exit() {
        // Quit

        quitFunction(0);
    }

    // Assertions
    public static bool fatalIf(
		bool pCondition,
		ushort pErrorCode,
		object pMessage = null,
		[CallerArgumentExpression(nameof(pCondition))] string pConditionString = "",
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        if (!pCondition) { return false; }

        fatalError($"<Condition met: {pConditionString}> " + pMessage, pErrorCode, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    public static bool failIf(
		bool pCondition,
		object pMessage = null,
		[CallerArgumentExpression(nameof(pCondition))] string pConditionString = "",
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        if (!pCondition) { return false; }

        print($"<Condition met: {pConditionString}> " + pMessage, pErrorLevel:ErrorLevel.ERROR, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;

    }

    public static bool fatalIfNow(
		string pCondition,
		ushort pErrorCode,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        fatalError($"<Condition met: {pCondition}> ", pErrorCode, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    public static bool failIf(
		string pCondition,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        print($"<Condition met: {pCondition}> ", pErrorLevel:ErrorLevel.ERROR, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    // functions

    // If your are wondering why theres not way to print without newlines...
    // Guess what? Godot does not support it! I was genuinely appalled learning this

    // What could have been:

    // private static void write(
	// 	object pMessage,
	// 	ErrorLevel pErrorLevel,
	// 	CallerInfoMode pCallerInfoMode,
	// 	string pMethodName,
	// 	string pFilepath,
	// 	int pLineNumber
	// ) {
	// 	string message = getFullMessage(pMessage?.ToString() ?? "null", pErrorLevel, pCallerInfoMode, pMethodName, pFilepath, pLineNumber);

	// 	// Check before we print
	// 	if (string.IsNullOrEmpty(message)) return;
        

    //     if (pErrorLevel == ErrorLevel.ERROR || pErrorLevel == ErrorLevel.FATAL_ERROR) {
    //         errorOutputFunction(message);
    //     }
    //     else {
    //         outputFunction(message);
    //     }
    // }

    private static void writeLine(
		object pMessage,
		ErrorLevel pErrorLevel,
		CallerInfoMode pCallerInfoMode,
		string pMethodName,
		string pFilepath,
		int pLineNumber
	) {
		string message = getFullMessage(pMessage?.ToString() ?? "null", pErrorLevel, pCallerInfoMode, pMethodName, pFilepath, pLineNumber);

		// Check before we print
		if (string.IsNullOrEmpty(message)) return;

        if (pErrorLevel == ErrorLevel.ERROR || pErrorLevel == ErrorLevel.FATAL_ERROR) {
            errorOutputLineFunction(message);
        }
        else {
            outputLineFunction(message);
        }
    }

    // Get the string based on error level
    private static string getFullMessage(
		string pMessage,
		ErrorLevel pErrorLevel,
		CallerInfoMode pCallerInfoMode,
		string pMethodName,
		string pFilepath,
		int pLineNumber
	) {

        // Detect if the string should be print based on error level
        if (!displayErrorLevel.shouldShow(pErrorLevel)) { return ""; }
		
        string prefix = "";

        // Add prefix
        switch (pErrorLevel) {
            
            case ErrorLevel.NONE:
                return pMessage;
            
            case ErrorLevel.DEBUG:
                prefix += "DEBUG :";
                break;

            case ErrorLevel.GOOD:
                prefix += "GOOD  :";
                break;

            case ErrorLevel.FAIL:
                prefix += "FAIL  :";
                break;

            case ErrorLevel.INFO:
                prefix += "INFO  :";
                break;
            
            case ErrorLevel.WARNING:
                prefix += "WARN  :";
                break;
            
            case ErrorLevel.ERROR:
                prefix += "ERROR :";
                break;

            case ErrorLevel.FATAL_ERROR:
                prefix += "FATAL :";
                break;

            default:
                return "";
        }

        if (pCallerInfoMode != CallerInfoMode.NONE) prefix += getCallerInfo(pErrorLevel, pCallerInfoMode, pMethodName, pFilepath, pLineNumber);

        return $"{prefix} {pMessage}";
    }

    private static string getCallerInfo(
		ErrorLevel pErrorLevel,
		CallerInfoMode pCallerInfoMode,
		string pMethodName,
		string pFilePath,
		int pLineNumber
	) {
        if (pCallerInfoMode == CallerInfoMode.SIMPLE || callerInfoSimple.shouldShow(pErrorLevel)) {
            return $" [{pMethodName}]";
        }
		else if (pCallerInfoMode == CallerInfoMode.ALL || callerInfoAll.shouldShow(pErrorLevel)) {
            return $" [{pMethodName} at {Path.GetFileName(pFilePath)}:{pLineNumber}]";
        }

		return "";
    }

    
    // types
    
    public class ShowErrorLevels {

        // vars

        public readonly bool showDebug;
        public readonly bool showGood;
        public readonly bool showFail;
        public readonly bool showNote;
        public readonly bool showWarning;
        public readonly bool showError;
        public readonly bool showFatalError;

        // helpers

        public readonly static ShowErrorLevels ALL = new ShowErrorLevels(true, true, true, true, true, true, true);

        public readonly static ShowErrorLevels NONE = new ShowErrorLevels(false, false, false, false, false, false, false);

		public readonly static ShowErrorLevels HIGH_PRIORITY_ONLY = new ShowErrorLevels(false, false, false, false, true, true, true);

        public readonly static ShowErrorLevels NORMAL = new ShowErrorLevels(false, true, true, true, true, true, true);

        public ShowErrorLevels(
            bool pShowDebug,
            bool pShowGood,
            bool pShowFail,
            bool pShowNote,
            bool pShowWarning,
            bool pShowError,
            bool pShowFatalError
        ) {
            showDebug = pShowDebug;
            showGood = pShowGood;
            showFail = pShowFail;
            showNote = pShowNote;
            showWarning = pShowWarning;
            showError = pShowError;
            showFatalError = pShowFatalError;
        }

        
        // functions

		public bool shouldShow(ErrorLevel pErrorLevel) {
			if (!showDebug && pErrorLevel == ErrorLevel.DEBUG) {
				return false;
			}

			if (!showGood && pErrorLevel == ErrorLevel.GOOD) {
				return false;
			}

			if (!showFail && pErrorLevel == ErrorLevel.FAIL) {
				return false;
			}

			if (!showNote && pErrorLevel == ErrorLevel.INFO) {
				return false;
			}

			if (!showWarning && pErrorLevel == ErrorLevel.WARNING) {
				return false;
			}

			if (!showError && pErrorLevel == ErrorLevel.ERROR) {
				return false;
			}

			if (!showFatalError && pErrorLevel == ErrorLevel.FATAL_ERROR) {
				return false;
			}

			return true;
		}
    }
    
    // enums

    public enum ErrorLevel {
        NONE,
        DEBUG,
        INFO,
        GOOD,
        FAIL,
        WARNING,
        ERROR,
        FATAL_ERROR,
    }

    public enum CallerInfoMode {
        AUTO,
        NONE,
		ALL,
        SIMPLE
    }

	public enum Verbosity {
		NONE,
		HIGH_PRIORITY_ONLY,
		NORMAL,
		ALL
	}
}