const inputClasses = 'bg-gray-800 border border-gray-600 rounded px-3 py-1.5 text-sm text-gray-100 w-64 font-mono';

export default function ConfigTab() {
  return (
    <div className="flex flex-col gap-6 font-mono">
      <div className="border border-gray-700 rounded-lg p-6 bg-gray-900">
        <h3 className="text-sm font-bold text-gray-200 mb-4">Connection</h3>
        <div className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-3 items-center">
          <label className="text-sm text-gray-400">Host</label>
          <input type="text" defaultValue="127.0.0.1" className={inputClasses} />
          <label className="text-sm text-gray-400">Port</label>
          <input type="text" defaultValue="5000" className={inputClasses} />
        </div>
      </div>

      <div className="border border-gray-700 rounded-lg p-6 bg-gray-900">
        <h3 className="text-sm font-bold text-gray-200 mb-1">Agent Settings</h3>
        <p className="text-xs text-gray-500 mb-4">Applied on next Start</p>
        <div className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-3 items-center">
          <label className="text-sm text-gray-400">Model</label>
          <select defaultValue="llama3.2:latest" className={inputClasses}>
            <option value="llama3.2:latest">llama3.2:latest</option>
            <option value="llama3.1:latest">llama3.1:latest</option>
            <option value="mistral:latest">mistral:latest</option>
            <option value="gemma2:latest">gemma2:latest</option>
          </select>
          <label className="text-sm text-gray-400">Memory Size</label>
          <input type="number" defaultValue={50} className={inputClasses} />
          <label className="text-sm text-gray-400">Scan Cooldown</label>
          <input type="number" defaultValue={20} className={inputClasses} />
          <label className="text-sm text-gray-400">Event Timeout</label>
          <input type="number" defaultValue={30} className={inputClasses} />
        </div>
      </div>
    </div>
  );
}
