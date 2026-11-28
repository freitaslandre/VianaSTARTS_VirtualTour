// ============================================================================
// VianaFicheiros.jslib  (só é usado na versão WebGL)
// Em WebGL, os ficheiros de Application.persistentDataPath vivem primeiro na
// memória do navegador. Esta função copia-os para o IndexedDB, para que a cache
// (manifesto.json e imagens) continue lá depois de fechar o separador.
// É chamada pelo POIDataManager depois de escrever ficheiros.
// ============================================================================
mergeInto(LibraryManager.library, {
  Viana_SincronizarFicheiros: function () {
    // false = da memória para o IndexedDB (gravar).
    FS.syncfs(false, function (erro) {
      if (erro) console.warn("[POIDataManager] Erro a gravar a cache no IndexedDB: " + erro);
    });
  }
});
