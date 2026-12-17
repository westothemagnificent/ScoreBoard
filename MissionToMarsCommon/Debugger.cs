using System.Runtime.CompilerServices;

namespace MissionToMarsCommon;

public static partial class Debugger {


    public static Action<string> outputLineFunction = Console.WriteLine;
    public static Action<string> errorOutputLineFunction = Console.Error.WriteLine;
    public static Action<ushort> quitFunction = (ushort code) => Environment.Exit(code);


    // make sure default value are updated with the default verbosity output on setVerbosity
    private static ShowErrorLevels displayErrorLevel = ShowErrorLevels.ALL;

	private static ShowErrorLevels callerInfoSimple = ShowErrorLevels.WARNING;
	private static ShowErrorLevels callerInfoAll = ShowErrorLevels.ERRORS;

	private static Verbosity verbosity = Verbosity.NORMAL_DEBUG;
    
    // api

    public static Verbosity setVerbosity(Verbosity pNewVerbosity, bool pQuiet = false) {

        if (verbosity == pNewVerbosity) return verbosity;

        switch(pNewVerbosity) {
            
            // FIXME: Verbosity.NONE still allows ErrorLevel.NONE messages to be printed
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
                displayErrorLevel = ShowErrorLevels.NORMAL;
                
                callerInfoSimple = ShowErrorLevels.NONE;
                callerInfoAll = ShowErrorLevels.HIGH_PRIORITY_ONLY;
                break;
            
            case Verbosity.NORMAL_DEBUG:
                displayErrorLevel = ShowErrorLevels.ALL;
                
                callerInfoSimple = ShowErrorLevels.WARNING;
                callerInfoAll = ShowErrorLevels.ERRORS;
                break;
            
            case Verbosity.ALL:
                displayErrorLevel = ShowErrorLevels.ALL;
                
                callerInfoSimple = ShowErrorLevels.HIGH_PRIORITY_ONLY.invert();
                callerInfoAll = ShowErrorLevels.HIGH_PRIORITY_ONLY;
                break;

        }

        Verbosity oldVerbosity = verbosity;
        
        verbosity = pNewVerbosity;

        if (!pQuiet) {
            print("Debugger verbosity changed! Above log(s) may have a incorrect verbosity", pErrorLevel:ErrorLevel.NONE);
        }

        return oldVerbosity;
    }

    public static Verbosity getVerbosity() {
        return verbosity;
    }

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

        fatalError($"<Condition met: {pConditionString}>{pMessage?.ToString() ?? " "}", pErrorCode, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    public static bool fatalIfNow(
		object pCondition,
		ushort pErrorCode,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        fatalError($"<Condition met: {pCondition?.ToString() ?? "[NO_MESSAGE_GIVEN]"}> ", pErrorCode, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    public static bool errorIf(
		bool pCondition,
		object pMessage = null,
		[CallerArgumentExpression(nameof(pCondition))] string pConditionString = "",
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        if (!pCondition) { return false; }

        print($"<Condition met: {pConditionString}>{pMessage?.ToString() ?? " "}", pErrorLevel:ErrorLevel.ERROR, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;

    }


    public static bool errorIfNow(
		object pCondition,
		[CallerMemberName] string pMemberName = "",
		[CallerFilePath] string pFilePath = "",
		[CallerLineNumber] int pLineNumber = -1
	) {
        print($"<Condition met: {pCondition?.ToString() ?? "[NO_MESSAGE_GIVEN]"}> ", pErrorLevel:ErrorLevel.ERROR, pMemberName:pMemberName, pFilePath:pFilePath, pLineNumber:pLineNumber);

        return true;
    }

    // miscellaneous

    // FIXME: Crashes on godot IOException from the editor redirecting the output stream
    public static void printBanner(string message) {
        int width = Console.WindowWidth - message.Length;
        string pattern = "_-";
        string line; // fallback in case logic below fails

        // build the repeated pattern line to fit the width
        int repeatCount = (int)Math.Ceiling((double)width / pattern.Length);
        line = string.Concat(Enumerable.Repeat(pattern, repeatCount)).Substring(0, width);

        print(line,    pErrorLevel:ErrorLevel.NONE);
        print(message, pErrorLevel:ErrorLevel.NONE);
        print(line,    pErrorLevel:ErrorLevel.NONE);
    }

    // FIXME: Crashes on godot IOException from the editor redirecting the output stream
    public static void printFancyBanner(string message) {
        int width = Console.WindowWidth;
        string pattern = "_-";
        string border = string.Concat(Enumerable.Repeat(pattern, (int) Math.Ceiling( (double) width / pattern.Length))).Substring(0, width);

        // framed message
        string framedMessage = $"|  {message}  |";
        int padding = Math.Max((width - framedMessage.Length) / 2, 0);
        string centeredMessage = new string(' ', padding) + framedMessage;

        // top banner
        string sigil = "█";
        string topBanner = string.Concat(Enumerable.Repeat(sigil, width));

        print(topBanner,       pErrorLevel:ErrorLevel.NONE);
        print(border,          pErrorLevel:ErrorLevel.NONE);
        print(centeredMessage, pErrorLevel:ErrorLevel.NONE);
        print("\n",            pErrorLevel:ErrorLevel.NONE);
        print(border,          pErrorLevel:ErrorLevel.NONE);
        print(topBanner,       pErrorLevel:ErrorLevel.NONE);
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
        // Leave blank strings for newlines
		if (message == null) return;

        if (pErrorLevel == ErrorLevel.ERROR || pErrorLevel == ErrorLevel.FATAL_ERROR) {
            errorOutputLineFunction(message);
        }
        else {
            outputLineFunction(message);
        }
    }

    // Get the string based on error level
    private static string getFullMessage(
		string pInputMessage,
		ErrorLevel pErrorLevel,
		CallerInfoMode pCallerInfoMode,
		string pMethodName,
		string pFilepath,
		int pLineNumber
	) {

        // Detect if the message should be printed based on error level
        if (!displayErrorLevel.shouldShow(pErrorLevel)) { return ""; }

        string message = getWithCallerInfo(pInputMessage, pErrorLevel, pCallerInfoMode, pMethodName, pFilepath, pLineNumber);
		
        string prefix = "";

        // Add prefix
        switch (pErrorLevel) {
            
            case ErrorLevel.NONE:
                return message;
            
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

        return $"{prefix} {message}";
    }

    private static string getWithCallerInfo(
        string pMessage,
		ErrorLevel pErrorLevel,
		CallerInfoMode pCallerInfoMode,
		string pMethodName,
		string pFilePath,
		int pLineNumber
	) {
        if (pCallerInfoMode == CallerInfoMode.NONE || pErrorLevel == ErrorLevel.NONE) { return pMessage; }

        if (pCallerInfoMode == CallerInfoMode.SIMPLE || callerInfoSimple.shouldShow(pErrorLevel)) {
            return $"[{pMethodName}@{Path.GetFileName(pFilePath)}:{pLineNumber}] {pMessage}";
        }
		else if (pCallerInfoMode == CallerInfoMode.ALL || callerInfoAll.shouldShow(pErrorLevel)) {
            // FIXME: Remove our internal calls from stack trace
            System.Diagnostics.StackTrace stackTrace = new(true);

            return $"{pMessage} {Environment.NewLine} Stack Trace: {Environment.NewLine} {stackTrace.ToString()}";
        }

		return pMessage;
    }

    
    // types
    
    public sealed class ShowErrorLevels {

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

        public readonly static ShowErrorLevels WARNING = new ShowErrorLevels(false, false, false, false, true, false, false);

        public readonly static ShowErrorLevels ERRORS = new ShowErrorLevels(false, false, false, false, false, true, true);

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

        public ShowErrorLevels and(ShowErrorLevels other) {
            return new ShowErrorLevels(
                showDebug && other.showDebug,
                showGood && other.showGood,
                showFail && other.showFail,
                showNote && other.showNote,
                showWarning && other.showWarning,
                showError && other.showError,
                showFatalError && other.showFatalError
            );
        }

        public ShowErrorLevels or(ShowErrorLevels other) {
            return new ShowErrorLevels(
                showDebug || other.showDebug,
                showGood || other.showGood,
                showFail || other.showFail,
                showNote || other.showNote,
                showWarning || other.showWarning,
                showError || other.showError,
                showFatalError || other.showFatalError
            );
        }

        public ShowErrorLevels invert() {
            return new ShowErrorLevels(
                !showDebug,
                !showGood,
                !showFail,
                !showNote,
                !showWarning,
                !showError,
                !showFatalError
            );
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
        NORMAL_DEBUG,
		ALL
	}
}