import { UmbRepositoryBase } from '@umbraco-cms/backoffice/repository';
import { SV_VARIABLES_STORE } from '../stores/variables-store.token.js';
import { makeRequest } from '../functions.js';

export class SvVariablesRepository extends UmbRepositoryBase {
  /**
   * @type {SvVariablesStore}
   */
  #dataStore;

  /**
   * @type {Promise<void>}
   */
  #initialized;

  /**
   * @type {Promise<void> | undefined}
   */
  #loading;

  constructor(host) {
    super(host);

    this.#initialized = this.consumeContext(SV_VARIABLES_STORE, (instance) => {
      this.#dataStore = instance;
    }).asPromise();
  }

  /**
   * Requests all server variables
   * @returns {Promise<Record<string, Record<string, unknown>>>}
   */
  async requestAll() {
    await this.#load();
    return this.#dataStore.getAll();
  }

  /**
   * Requests a section of server variables
   * @param section
   * @returns {Promise<Record<string, unknown> | undefined>}
   */
  async requestSection(section) {
    await this.#load();
    return this.#dataStore.getSection(section);
  }

  // Loads once and shares the request; a failed load rejects and is tried again on the next request.
  #load() {
    this.#loading ??= this.#initialized
      .then(() => makeRequest(this._host, '/umbraco/servervariables/api/v1', 'GET'))
      .then((data) => this.#dataStore.setData(data))
      .catch((error) => {
        this.#loading = undefined;
        throw new Error(`Failed to get the server variables: ${error.message}`);
      });
    return this.#loading;
  }
}

export default SvVariablesRepository;
