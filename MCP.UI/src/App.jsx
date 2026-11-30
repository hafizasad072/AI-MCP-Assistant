
import { useState, useRef, useEffect } from "react";
import {
  Plus,
  MessageSquare,
  Settings,
  Moon,
  Sun,
  Send,
  Bot,
  User,
  Sparkles,
  LoaderCircle,
  PanelLeftClose,
  Wrench,
  CheckCircle2,
  ChevronDown,
  Terminal,
} from "lucide-react";

import { streamChat } from "./services/chatService";

export default function App() {
  const [darkMode, setDarkMode] = useState(true);
  const [sidebarOpen, setSidebarOpen] = useState(true);
  const [input, setInput] = useState("");
  const [messages, setMessages] = useState([]);
  const [loading, setLoading] = useState(false);

  const abortControllerRef = useRef(null);
  const messagesEndRef = useRef(null);
  const inputRef = useRef(null);

  const scrollToBottom = () => {
    messagesEndRef.current?.scrollIntoView({
      behavior: "smooth",
    });
  };

  useEffect(() => {
    scrollToBottom();
  }, [messages]);

  const handleSend = async (text = input) => {
    const message = text.trim();

    if (!message || loading) return;

    setInput("");

    const userMessage = {
      id: crypto.randomUUID(),
      role: "user",
      content: message,
    };

    const assistantMessage = {
      id: crypto.randomUUID(),
      role: "assistant",
      content: "",
      activities: [],
    };

    setMessages((previous) => [
      ...previous,
      userMessage,
      assistantMessage,
    ]);

    setLoading(true);

    const controller = new AbortController();
    abortControllerRef.current = controller;

    try {
      await streamChat(
        message,
        (event) => {
          setMessages((previous) =>
            previous.map((item) => {
              if (item.id !== assistantMessage.id) {
                return item;
              }

              // MCP tool execution started
              if (event.type === "tool_start") {
                return {
                  ...item,
                  activities: [
                    ...item.activities,
                    {
                      id: crypto.randomUUID(),
                      toolName: event.toolName,
                      arguments: event.arguments,
                      result: null,
                      status: "running",
                    },
                  ],
                };
              }

              // MCP tool execution completed
              if (event.type === "tool_complete") {
                const activities = [...item.activities];

                const activityIndex = activities.findLastIndex(
                  (activity) =>
                    activity.toolName === event.toolName &&
                    activity.status === "running"
                );

                if (activityIndex !== -1) {
                  activities[activityIndex] = {
                    ...activities[activityIndex],
                    arguments: event.arguments,
                    result: event.result,
                    status: "completed",
                  };
                }

                return {
                  ...item,
                  activities,
                };
              }

              // Assistant response content
              if (event.type === "content") {
                return {
                  ...item,
                  content: item.content + (event.content || ""),
                };
              }

              return item;
            })
          );

          requestAnimationFrame(scrollToBottom);
        },
        controller.signal
      );
    } catch (error) {
      if (error.name !== "AbortError") {
        setMessages((previous) =>
          previous.map((item) =>
            item.id === assistantMessage.id
              ? {
                  ...item,
                  content:
                    item.content +
                    (item.content ? "\n\n" : "") +
                    `Sorry, something went wrong: ${error.message}`,
                }
              : item
          )
        );
      }
    } finally {
      setLoading(false);
      abortControllerRef.current = null;
      requestAnimationFrame(scrollToBottom);
      inputRef.current?.focus();
    }
  };

  const handleNewChat = () => {
    if (loading) return;

    setMessages([]);
    setInput("");
    inputRef.current?.focus();
  };

  const handleKeyDown = (event) => {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      handleSend();
    }
  };

  const suggestions = [
    {
      title: "Current date and time",
      description: "Get the current time in Lahore",
      prompt: "What time is it in Lahore right now?",
    },
    {
      title: "Calculator",
      description: "Calculate mathematical expressions",
      prompt: "Calculate 1250 * 24 + 350",
    },
    {
      title: "Explain something",
      description: "Ask a question and get an explanation",
      prompt: "Explain how MCP works with Ollama.",
    },
  ];

  const isDark = darkMode;

  const theme = {
    app: isDark
      ? "bg-[#0b0d14] text-slate-100"
      : "bg-slate-50 text-slate-900",
    sidebar: isDark
      ? "bg-[#10131d] border-slate-800"
      : "bg-white border-slate-200",
    panel: isDark
      ? "bg-[#111521] border-slate-800"
      : "bg-white border-slate-200",
    muted: isDark ? "text-slate-400" : "text-slate-500",
    hover: isDark
      ? "hover:bg-slate-800/70"
      : "hover:bg-slate-100",
    input: isDark
      ? "bg-[#151a27] border-slate-700 text-white placeholder:text-slate-500"
      : "bg-white border-slate-300 text-slate-900 placeholder:text-slate-400",
    assistant: isDark
      ? "bg-[#151a27] border-slate-800"
      : "bg-white border-slate-200",
    user: isDark
      ? "bg-indigo-600 text-white"
      : "bg-indigo-600 text-white",
  };

  return (
    <div className={`flex h-screen overflow-hidden ${theme.app}`}>
      {/* Sidebar */}
      {sidebarOpen && (
        <aside
          className={`flex w-72 shrink-0 flex-col border-r ${theme.sidebar}`}
        >
          <div className="flex items-center justify-between p-5">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-500 to-purple-600">
                <Sparkles size={21} className="text-white" />
              </div>

              <div>
                <h1 className="font-semibold tracking-tight">
                  Local AI
                </h1>
                <p className={`text-xs ${theme.muted}`}>
                  Ollama Assistant
                </p>
              </div>
            </div>

            <button
              onClick={() => setSidebarOpen(false)}
              className={`rounded-lg p-2 ${theme.hover}`}
              title="Close sidebar"
            >
              <PanelLeftClose size={18} />
            </button>
          </div>

          <div className="px-4">
            <button
              onClick={handleNewChat}
              disabled={loading}
              className="flex w-full items-center justify-center gap-2 rounded-xl bg-indigo-600 px-4 py-3 text-sm font-medium text-white transition hover:bg-indigo-500 disabled:opacity-50"
            >
              <Plus size={18} />
              New Chat
            </button>
          </div>

          <div className="mt-8 px-4">
            <p
              className={`mb-3 px-2 text-xs font-semibold uppercase tracking-wider ${theme.muted}`}
            >
              Workspace
            </p>

            <button
              className={`flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm ${theme.hover}`}
            >
              <MessageSquare size={17} />
              Current conversation
            </button>
          </div>

          <div className="mt-auto border-t border-slate-800/70 p-4">
            <button
              onClick={() => setDarkMode(!darkMode)}
              className={`flex w-full items-center gap-3 rounded-lg px-3 py-3 text-sm ${theme.hover}`}
            >
              {isDark ? <Sun size={18} /> : <Moon size={18} />}
              {isDark ? "Light mode" : "Dark mode"}
            </button>

            <button
              className={`flex w-full items-center gap-3 rounded-lg px-3 py-3 text-sm ${theme.hover}`}
            >
              <Settings size={18} />
              Settings
            </button>

            <div
              className={`mt-3 flex items-center gap-3 rounded-xl p-3 ${
                isDark ? "bg-slate-800/50" : "bg-slate-100"
              }`}
            >
              <div className="flex h-9 w-9 items-center justify-center rounded-full bg-gradient-to-br from-indigo-500 to-purple-600 text-sm font-semibold text-white">
                AI
              </div>

              <div>
                <p className="text-sm font-medium">Local Assistant</p>
                <p className={`text-xs ${theme.muted}`}>
                  Llama 3.1
                </p>
              </div>
            </div>
          </div>
        </aside>
      )}

      {/* Main content */}
      <main className="flex min-w-0 flex-1 flex-col">
        {/* Header */}
        <header
          className={`flex h-16 shrink-0 items-center justify-between border-b px-5 ${theme.sidebar}`}
        >
          <div className="flex items-center gap-3">
            {!sidebarOpen && (
              <button
                onClick={() => setSidebarOpen(true)}
                className={`rounded-lg p-2 ${theme.hover}`}
              >
                <PanelLeftClose size={19} />
              </button>
            )}

            <div>
              <h2 className="text-sm font-semibold">
                AI Assistant
              </h2>
              <p className={`text-xs ${theme.muted}`}>
                Local AI · MCP enabled
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <span className="flex items-center gap-2 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-3 py-1.5 text-xs font-medium text-emerald-500">
              <span className="h-2 w-2 rounded-full bg-emerald-500" />
              Connected
            </span>
          </div>
        </header>

        {/* Messages */}
        <div className="flex-1 overflow-y-auto">
          <div className="mx-auto max-w-4xl px-4 py-8 sm:px-6">
            {messages.length === 0 ? (
              <div className="flex min-h-[65vh] flex-col items-center justify-center">
                <div className="mb-6 flex h-16 w-16 items-center justify-center rounded-2xl bg-gradient-to-br from-indigo-500 to-purple-600 shadow-lg shadow-indigo-500/20">
                  <Sparkles size={30} className="text-white" />
                </div>

                <h2 className="text-3xl font-semibold tracking-tight">
                  How can I help you?
                </h2>

                <p
                  className={`mt-3 max-w-md text-center text-sm leading-6 ${theme.muted}`}
                >
                  Ask anything. Your local AI assistant can use
                  connected MCP tools to perform tasks and retrieve
                  information.
                </p>

                <div className="mt-10 grid w-full max-w-2xl gap-3 sm:grid-cols-3">
                  {suggestions.map((suggestion) => (
                    <button
                      key={suggestion.title}
                      onClick={() => handleSend(suggestion.prompt)}
                      className={`rounded-xl border p-4 text-left transition hover:border-indigo-500/50 hover:-translate-y-0.5 ${theme.panel}`}
                    >
                      <p className="text-sm font-semibold">
                        {suggestion.title}
                      </p>
                      <p
                        className={`mt-2 text-xs leading-5 ${theme.muted}`}
                      >
                        {suggestion.description}
                      </p>
                    </button>
                  ))}
                </div>
              </div>
            ) : (
              <div className="space-y-8">
                {messages.map((message) => (
                  <div
                    key={message.id}
                    className={`flex gap-3 ${
                      message.role === "user"
                        ? "justify-end"
                        : "justify-start"
                    }`}
                  >
                    {message.role === "assistant" && (
                      <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-500 to-purple-600">
                        <Bot size={19} className="text-white" />
                      </div>
                    )}

                    <div
                      className={`min-w-0 max-w-[85%] ${
                        message.role === "user"
                          ? "order-first"
                          : ""
                      }`}
                    >
                      {message.role === "user" ? (
                        <div
                          className={`rounded-2xl rounded-tr-sm px-4 py-3 text-sm leading-7 ${theme.user}`}
                        >
                          {message.content}
                        </div>
                      ) : (
                        <div
                          className={`rounded-2xl rounded-tl-sm border px-4 py-4 ${theme.assistant}`}
                        >
                          {/* MCP activities */}
                          {message.activities?.length > 0 && (
                            <div className="mb-4 space-y-2">
                              {message.activities.map((activity) => (
                                <details
                                  key={activity.id}
                                  className={`group overflow-hidden rounded-xl border ${
                                    isDark
                                      ? "border-slate-700 bg-slate-900/60"
                                      : "border-slate-200 bg-slate-50"
                                  }`}
                                >
                                  <summary className="flex cursor-pointer list-none items-center gap-3 px-3 py-3">
                                    <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-indigo-500/10 text-indigo-400">
                                      <Wrench size={16} />
                                    </div>

                                    <div className="min-w-0 flex-1">
                                      <p className="text-xs font-semibold">
                                        {activity.toolName}
                                      </p>
                                      <p
                                        className={`mt-0.5 text-xs ${theme.muted}`}
                                      >
                                        {activity.status === "running"
                                          ? "Executing MCP tool..."
                                          : "Tool execution completed"}
                                      </p>
                                    </div>

                                    {activity.status === "running" ? (
                                      <LoaderCircle
                                        size={17}
                                        className="animate-spin text-indigo-400"
                                      />
                                    ) : (
                                      <CheckCircle2
                                        size={17}
                                        className="text-emerald-500"
                                      />
                                    )}

                                    <ChevronDown
                                      size={16}
                                      className={`transition-transform group-open:rotate-180 ${theme.muted}`}
                                    />
                                  </summary>

                                  <div className="space-y-3 border-t border-slate-700/50 px-3 py-3">
                                    <div>
                                      <p
                                        className={`mb-2 flex items-center gap-2 text-xs font-semibold ${theme.muted}`}
                                      >
                                        <Terminal size={13} />
                                        Arguments
                                      </p>

                                      <pre className="overflow-x-auto rounded-lg bg-black/20 p-3 text-xs leading-5 text-indigo-300">
                                        {activity.arguments || "{}"}
                                      </pre>
                                    </div>

                                    {activity.result !== null && (
                                      <div>
                                        <p
                                          className={`mb-2 text-xs font-semibold ${theme.muted}`}
                                        >
                                          Tool Result
                                        </p>

                                        <pre className="max-h-52 overflow-auto whitespace-pre-wrap break-words rounded-lg bg-black/20 p-3 text-xs leading-5 text-emerald-400">
                                          {activity.result}
                                        </pre>
                                      </div>
                                    )}
                                  </div>
                                </details>
                              ))}
                            </div>
                          )}

                          {/* Assistant response */}
                          {message.content ? (
                            <div className="whitespace-pre-wrap break-words text-sm leading-7">
                              {message.content}
                            </div>
                          ) : (
                            message.activities?.length === 0 && (
                              <div
                                className={`flex items-center gap-2 text-sm ${theme.muted}`}
                              >
                                <LoaderCircle
                                  size={16}
                                  className="animate-spin"
                                />
                                Thinking...
                              </div>
                            )
                          )}
                        </div>
                      )}
                    </div>

                    {message.role === "user" && (
                      <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-slate-600">
                        <User size={18} className="text-white" />
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}

            <div ref={messagesEndRef} />
          </div>
        </div>

        {/* Composer */}
        <div className={`shrink-0 border-t p-4 ${theme.sidebar}`}>
          <div className="mx-auto max-w-4xl">
            <div
              className={`flex items-end gap-3 rounded-2xl border p-3 shadow-lg ${theme.input}`}
            >
              <textarea
                ref={inputRef}
                value={input}
                onChange={(event) => setInput(event.target.value)}
                onKeyDown={handleKeyDown}
                placeholder="Message your AI assistant..."
                rows={1}
                disabled={loading}
                className="max-h-40 min-h-10 flex-1 resize-none bg-transparent px-2 py-2 text-sm outline-none disabled:opacity-50"
              />

              <button
                onClick={() => handleSend()}
                disabled={!input.trim() || loading}
                className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-indigo-600 text-white transition hover:bg-indigo-500 disabled:cursor-not-allowed disabled:opacity-40"
                title="Send message"
              >
                {loading ? (
                  <LoaderCircle size={19} className="animate-spin" />
                ) : (
                  <Send size={18} />
                )}
              </button>
            </div>

            <p
              className={`mt-3 text-center text-xs ${theme.muted}`}
            >
              Powered by Ollama · Llama 3.1 · Model Context Protocol
            </p>
          </div>
        </div>
      </main>
    </div>
  );
}
