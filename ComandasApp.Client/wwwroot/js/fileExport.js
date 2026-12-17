window.comandasExport = {
    downloadTextFile: function (filename, content, mimeType) {
        const blob = new Blob(["\uFEFF" + content], { type: mimeType || "text/csv;charset=utf-8;" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        URL.revokeObjectURL(url);
    }
};
