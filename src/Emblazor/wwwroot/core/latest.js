/**
 * Runs saves one at a time and drops all but the newest of those still waiting, so the server ends up with what
 * the page shows. `save` should read the page when it runs; `superseded()` tells it that a newer save is waiting,
 * so a failure mustn't put an older value back.
 */
export function latestWins() {
    let chain = Promise.resolve();
    let newest = 0;
    return save => {
        const mine = ++newest;
        const superseded = () => mine !== newest;
        chain = chain.then(() => (superseded() ? undefined : save(superseded))).catch(error => console.error(error));
        return chain;
    };
}
