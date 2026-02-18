import { useState } from 'react'
import TopBar from './components/TopBar'
import StatusBar from './components/StatusBar'
import DecisionLog from './components/DecisionLog'
import WorldView from './components/WorldView'
import MemoryTab from './components/MemoryTab'
import LLMDebugTab from './components/LLMDebugTab'
import NetworkTab from './components/NetworkTab'
import ServerLogTab from './components/ServerLogTab'
import ConfigTab from './components/ConfigTab'

const TABS = [
  { id: 'world', label: 'World View' },
  { id: 'memory', label: 'Memory' },
  { id: 'llm', label: 'LLM Debug' },
  { id: 'network', label: 'Network' },
  { id: 'server', label: 'Server Log' },
  { id: 'config', label: 'Config' },
]

function App() {
  const [activeTab, setActiveTab] = useState('world')

  const renderTab = () => {
    switch (activeTab) {
      case 'world': return <WorldView />
      case 'memory': return <MemoryTab />
      case 'llm': return <LLMDebugTab />
      case 'network': return <NetworkTab />
      case 'server': return <ServerLogTab />
      case 'config': return <ConfigTab />
      default: return <WorldView />
    }
  }

  return (
    <div className="flex flex-col h-screen bg-gray-950 text-gray-100">
      {/* Top Bar */}
      <TopBar />

      {/* Main Content: Tabs + Decision Log */}
      <div className="flex flex-1 min-h-0">
        {/* Left: Tab Area */}
        <div className="flex flex-col flex-1 min-w-0">
          {/* Tab Buttons */}
          <div className="flex border-b border-gray-700 bg-gray-900">
            {TABS.map(tab => (
              <button
                key={tab.id}
                onClick={() => setActiveTab(tab.id)}
                className={`px-4 py-2 text-sm font-mono transition-colors
                  ${activeTab === tab.id
                    ? 'text-white bg-gray-800 border-b-2 border-blue-500'
                    : 'text-gray-400 hover:text-gray-200 hover:bg-gray-800/50'
                  }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {/* Tab Content */}
          <div className="flex-1 overflow-auto p-4">
            {renderTab()}
          </div>
        </div>

        {/* Right: Decision Log */}
        <div className="w-[350px] border-l border-gray-700 flex-shrink-0">
          <DecisionLog />
        </div>
      </div>

      {/* Status Bar */}
      <StatusBar />
    </div>
  )
}

export default App
