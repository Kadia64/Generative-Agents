import { mockLLMPrompt, mockLLMResponse } from '../mockData'

export default function LLMDebugTab() {
  return (
    <div className="flex flex-col h-full min-h-0 gap-3 p-3 font-mono">
      {/* Top Panel: Prompt Sent to LLM */}
      <div className="flex-1 min-h-0 flex flex-col border border-gray-700 rounded-lg bg-gray-900">
        <div className="px-4 py-2 text-sm font-bold text-gray-300 border-b border-gray-700">
          Prompt Sent to LLM
        </div>
        <div className="flex-1 min-h-0 overflow-auto bg-gray-800 p-4">
          <pre className="text-xs text-gray-300 whitespace-pre-wrap font-mono">
            <code>
{`=== SYSTEM PROMPT ===
${mockLLMPrompt.system}

=== USER MESSAGE ===
${mockLLMPrompt.user}`}
            </code>
          </pre>
        </div>
      </div>

      {/* Bottom Panel: Raw LLM Response */}
      <div className="flex-1 min-h-0 flex flex-col border border-gray-700 rounded-lg bg-gray-900">
        <div className="px-4 py-2 text-sm font-bold text-gray-300 border-b border-gray-700">
          Raw LLM Response
        </div>
        <div className="flex-1 min-h-0 overflow-auto bg-gray-800 p-4">
          <pre className="text-xs text-gray-300 whitespace-pre-wrap font-mono">
            <code>
{`=== RAW RESPONSE ===
${mockLLMResponse.raw}

`}<span className="text-green-400 font-bold">{"=== PARSED RESULT ==="}</span>{`
${JSON.stringify(mockLLMResponse.parsed, null, 2)}`}
            </code>
          </pre>
        </div>
      </div>
    </div>
  )
}
